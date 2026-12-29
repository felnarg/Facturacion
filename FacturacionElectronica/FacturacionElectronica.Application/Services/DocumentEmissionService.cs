using Facturacion.Shared.Events;
using FacturacionElectronica.Application.Abstractions;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FacturacionElectronica.Application.Services;

public interface IDocumentEmissionService
{
    Task<DocumentoElectronico> EmitAsync(Guid documentoId, CancellationToken cancellationToken = default);
    Task<DocumentoElectronico> RetransmitAsync(Guid documentoId, CancellationToken cancellationToken = default);
    Task<DocumentoElectronico> IssueNoteAsync(IssueNoteRequest request, CancellationToken cancellationToken = default);
    Task<int> ProcessContingencyQueueAsync(CancellationToken cancellationToken = default);
}

public sealed class IssueNoteRequest
{
    public Guid DocumentoReferenciaId { get; init; }
    public TipoDocumento TipoDocumento { get; init; }
    public string CodigoDiscrepancia { get; init; } = "2";
    public string DescripcionDiscrepancia { get; init; } = "Anulación del documento electrónico";
    public string? Observaciones { get; init; }
}

public sealed class DocumentEmissionService : IDocumentEmissionService
{
    private readonly IDocumentoElectronicoRepository _documentoRepository;
    private readonly IEmisorRepository _emisorRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly INumeracionDocumentoRepository _numeracionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IXmlGeneratorService _xmlGenerator;
    private readonly IFirmaDigitalService _firmaDigital;
    private readonly IDianSoapService _dianSoap;
    private readonly ICertificateMaterializer _certificateMaterializer;
    private readonly IPdfGeneratorService _pdfGenerator;
    private readonly IAttachedDocumentService _attachedDocumentService;
    private readonly IIntegrationEventPublisher _eventBus;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DocumentEmissionService> _logger;

    public DocumentEmissionService(
        IDocumentoElectronicoRepository documentoRepository,
        IEmisorRepository emisorRepository,
        IClienteRepository clienteRepository,
        INumeracionDocumentoRepository numeracionRepository,
        IUnitOfWork unitOfWork,
        IXmlGeneratorService xmlGenerator,
        IFirmaDigitalService firmaDigital,
        IDianSoapService dianSoap,
        ICertificateMaterializer certificateMaterializer,
        IPdfGeneratorService pdfGenerator,
        IAttachedDocumentService attachedDocumentService,
        IIntegrationEventPublisher eventBus,
        IConfiguration configuration,
        ILogger<DocumentEmissionService> logger)
    {
        _documentoRepository = documentoRepository;
        _emisorRepository = emisorRepository;
        _clienteRepository = clienteRepository;
        _numeracionRepository = numeracionRepository;
        _unitOfWork = unitOfWork;
        _xmlGenerator = xmlGenerator;
        _firmaDigital = firmaDigital;
        _dianSoap = dianSoap;
        _certificateMaterializer = certificateMaterializer;
        _pdfGenerator = pdfGenerator;
        _attachedDocumentService = attachedDocumentService;
        _eventBus = eventBus;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<DocumentoElectronico> EmitAsync(Guid documentoId, CancellationToken cancellationToken = default)
    {
        var documento = await RequireDocumentoAsync(documentoId);
        var emisor = await RequireEmisorAsync(documento.EmisorId);
        var cliente = await RequireClienteAsync(documento.ClienteId);
        var numeracion = await RequireNumeracionAsync(emisor.Codigo, documento.TipoDocumento);
        var referencia = documento.DocumentoReferenciaId is { } refId
            ? await _documentoRepository.GetWithAllAsync(refId)
            : null;

        var ambientePruebas = !string.Equals(_configuration["Dian:AmbientePruebas"], "false", StringComparison.OrdinalIgnoreCase);
        documento.AsignarTipoFactura(
            string.IsNullOrWhiteSpace(documento.InvoiceTypeCode)
                ? DianDocumentCatalog.ResolveInvoiceTypeCode(documento.TipoDocumento)
                : documento.InvoiceTypeCode,
            DianDocumentCatalog.TipoAmbiente(ambientePruebas));
        documento.AsignarDatosPos(emisor.CajaCodigo, emisor.CajeroNombre, emisor.PuntoVentaNombre);

        var xml = await _xmlGenerator.GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = documento,
            Emisor = emisor,
            Cliente = cliente,
            Numeracion = numeracion,
            AmbientePruebas = ambientePruebas,
            DocumentoReferencia = referencia
        });
        documento.MarcarComoGenerado(xml);

        var firma = await _firmaDigital.FirmarDocumentoAsync(xml, emisor, documento, cliente, ambientePruebas, numeracion);
        documento.MarcarComoFirmado(firma.XmlFirmado, firma.Cufe);
        documento.GenerarQrCode(DianDocumentCatalog.ResolveQrUrl(firma.Cufe, ambientePruebas));

        await TransmitAndPersistAsync(documento, emisor, cliente, numeracion, ambientePruebas, cancellationToken);
        return documento;
    }

    public async Task<DocumentoElectronico> RetransmitAsync(Guid documentoId, CancellationToken cancellationToken = default)
    {
        var documento = await RequireDocumentoAsync(documentoId);
        if (documento.XmlFirmado is not { Length: > 0 })
        {
            return await EmitAsync(documentoId, cancellationToken);
        }

        var emisor = await RequireEmisorAsync(documento.EmisorId);
        var cliente = await RequireClienteAsync(documento.ClienteId);
        var numeracion = await _numeracionRepository.GetActivaByEmisorAndTipoAsync(emisor.Codigo, documento.TipoDocumento);
        var ambientePruebas = !string.Equals(_configuration["Dian:AmbientePruebas"], "false", StringComparison.OrdinalIgnoreCase);
        await TransmitAndPersistAsync(documento, emisor, cliente, numeracion, ambientePruebas, cancellationToken);
        return documento;
    }

    public async Task<DocumentoElectronico> IssueNoteAsync(IssueNoteRequest request, CancellationToken cancellationToken = default)
    {
        if (request is not { DocumentoReferenciaId: var refId } || refId == Guid.Empty)
        {
            throw new ArgumentException("El documento de referencia es obligatorio.");
        }

        if (request.TipoDocumento is not (TipoDocumento.NotaCredito or TipoDocumento.NotaDebito or TipoDocumento.NotaAjustePos))
        {
            throw new ArgumentException("El tipo de nota no es válido.");
        }

        var original = await RequireDocumentoAsync(request.DocumentoReferenciaId);
        if (original.Cufe is not { Length: > 0 })
        {
            throw new InvalidOperationException("El documento original debe estar firmado y tener CUFE/CUDE.");
        }

        var emisor = await RequireEmisorAsync(original.EmisorId);
        var cliente = await RequireClienteAsync(original.ClienteId);
        var numeracion = await RequireNumeracionAsync(emisor.Codigo, request.TipoDocumento);
        var ahora = DateTime.UtcNow;

        var nota = new DocumentoElectronico(
            numeracion.ObtenerSiguienteNumero(),
            request.TipoDocumento,
            ahora,
            ahora,
            emisor.Codigo,
            cliente.Codigo);

        if (request.Observaciones is { Length: > 0 })
        {
            nota.ActualizarObservaciones(request.Observaciones);
        }

        nota.VincularDocumentoReferencia(
            original.Id,
            original.NumeroDocumento,
            original.Cufe,
            original.FechaEmision,
            request.CodigoDiscrepancia,
            request.DescripcionDiscrepancia);

        foreach (var item in original.Items.OrderBy(i => i.Orden))
        {
            var clone = new ItemDocumento(
                item.Orden,
                item.Codigo,
                item.Descripcion,
                item.Cantidad,
                item.UnidadMedida,
                item.ValorUnitario,
                nota.Id);
            if (item.Descuento is not null)
            {
                clone.AplicarDescuento(item.Descuento);
            }

            nota.AgregarItem(clone);
            foreach (var tax in original.Impuestos.Where(t => t.ItemDocumentoId == item.Id))
            {
                nota.AgregarImpuesto(ImpuestoDocumento.CrearConValor(
                    tax.TipoImpuesto,
                    tax.Porcentaje,
                    tax.BaseGravable,
                    tax.Valor,
                    tax.CodigoTributo,
                    tax.NombreTributo,
                    nota.Id,
                    clone.Id));
            }
        }

        foreach (var pago in original.Pagos)
        {
            var pagoNota = new PagoDocumento(pago.MetodoPago, pago.Valor, ahora, pago.Referencia + "-N", nota.Id);
            pagoNota.AsignarMedioDian(pago.PaymentForm, pago.PaymentMeansCode);
            nota.AgregarPago(pagoNota);
        }

        await _documentoRepository.AddAsync(nota);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await EmitAsync(nota.Id, cancellationToken);
    }

    public async Task<int> ProcessContingencyQueueAsync(CancellationToken cancellationToken = default)
    {
        var pendientes = await _documentoRepository.GetContingenciaPendienteAsync();
        var processed = 0;
        foreach (var documento in pendientes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!documento.EstaEnVentanaContingencia(DateTime.UtcNow))
            {
                documento.MarcarContingenciaVencida();
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                processed++;
                continue;
            }

            try
            {
                await RetransmitAsync(documento.Id, cancellationToken);
                processed++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reintento de contingencia fallido para {Numero}", documento.NumeroDocumento);
            }
        }

        return processed;
    }

    private async Task TransmitAndPersistAsync(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento? numeracion,
        bool ambientePruebas,
        CancellationToken cancellationToken)
    {
        using var certificate = _certificateMaterializer.Load(emisor);
        documento.RegistrarIntentoTransmision();
        documento.MarcarComoTransmitido(DateTime.UtcNow);

        RespuestaDianWs respuesta;
        try
        {
            var testSetId = _configuration["Dian:TestSetId"] ?? string.Empty;
            if (ambientePruebas && testSetId is { Length: > 0 } && testSetId != "CONFIGURE_YOUR_TESTSET_ID_HERE")
            {
                respuesta = await _dianSoap.TransmitirDocumentoPruebasAsync(
                    documento.XmlFirmado, documento.NumeroDocumento, testSetId, certificate);
            }
            else if (ambientePruebas)
            {
                respuesta = await _dianSoap.EnviarFacturaSincronaAsync(
                    documento.XmlFirmado, documento.NumeroDocumento, emisor.Codigo, true, certificate);
            }
            else
            {
                respuesta = await _dianSoap.EnviarFacturaSincronaAsync(
                    documento.XmlFirmado, documento.NumeroDocumento, emisor.Codigo, false, certificate);
            }

            if (respuesta.EnProceso && (respuesta.ZipKey is { Length: > 0 } || respuesta.TrackId is { Length: > 0 }))
            {
                var key = respuesta.ZipKey ?? respuesta.TrackId!;
                respuesta = await _dianSoap.ConsultarEstadoZipAsync(key, ambientePruebas, certificate);
            }
        }
        catch (DianTransmissionException ex) when (ex.IsConnectivityFailure)
        {
            documento.MarcarPendienteContingencia("04", DateTime.UtcNow.AddHours(48));
            await PersistArtifactsAsync(documento, emisor, cliente, numeracion, ambientePruebas);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogWarning(ex, "DIAN no disponible. Documento {Numero} quedó en contingencia.", documento.NumeroDocumento);
            return;
        }

        documento.RegistrarResultadoDian(
            respuesta.Descripcion,
            respuesta.Aceptado,
            respuesta.FechaRespuesta,
            respuesta.TrackId,
            respuesta.ZipKey,
            respuesta.CodigoEstado,
            respuesta.ApplicationResponseXml);

        await PersistArtifactsAsync(documento, emisor, cliente, numeracion, ambientePruebas);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var pdfBytes = string.IsNullOrWhiteSpace(documento.PdfBase64)
            ? []
            : Convert.FromBase64String(documento.PdfBase64);

        _eventBus.Publish("factura.transmitida.dian", new FacturaTransmitidaDian(
            documento.Id,
            documento.NumeroDocumento,
            emisor.Codigo,
            emisor.RazonSocial,
            emisor.Contacto?.Email ?? string.Empty,
            cliente.Codigo,
            cliente.RazonSocial,
            cliente.Contacto?.Email ?? string.Empty,
            documento.Subtotal.Valor,
            documento.TotalImpuestos.Valor,
            documento.Total.Valor,
            documento.FechaEmision,
            documento.Cufe,
            respuesta.Aceptado,
            respuesta.Descripcion,
            respuesta.TrackId)
        {
            PdfBase64 = documento.PdfBase64,
            XmlFirmado = documento.XmlFirmado,
            AttachedDocumentXml = documento.AttachedDocumentXml,
            ApplicationResponseXml = documento.ApplicationResponseXml
        });

        _logger.LogInformation("Documento {Numero} transmitido. Aceptado={Aceptado} PdfBytes={Pdf}",
            documento.NumeroDocumento, respuesta.Aceptado, pdfBytes.Length);
    }

    private Task PersistArtifactsAsync(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento? numeracion,
        bool ambientePruebas)
    {
        var pdf = _pdfGenerator.GenerarPdf(documento, emisor, cliente, numeracion);
        var attached = _attachedDocumentService.GenerarAttachedDocument(documento, emisor, cliente, ambientePruebas);
        documento.GuardarArtefactos(Convert.ToBase64String(pdf), attached);
        return Task.CompletedTask;
    }

    private async Task<DocumentoElectronico> RequireDocumentoAsync(Guid id)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is not { Id: var found } || found == Guid.Empty)
        {
            throw new InvalidOperationException("Documento electrónico no encontrado.");
        }

        return documento;
    }

    private async Task<Emisor> RequireEmisorAsync(string nit)
    {
        var emisor = await _emisorRepository.GetByNitAsync(nit);
        if (emisor is not { Codigo: { Length: > 0 } })
        {
            throw new InvalidOperationException("Emisor no encontrado.");
        }

        return emisor;
    }

    private async Task<Cliente> RequireClienteAsync(string id)
    {
        var cliente = await _clienteRepository.GetByIdentificacionAsync(id);
        if (cliente is not { Codigo: { Length: > 0 } })
        {
            throw new InvalidOperationException("Cliente no encontrado.");
        }

        return cliente;
    }

    private async Task<NumeracionDocumento> RequireNumeracionAsync(string emisorId, TipoDocumento tipo)
    {
        var numeracion = await _numeracionRepository.GetActivaByEmisorAndTipoAsync(emisorId, tipo)
            ?? await _numeracionRepository.GetByEmisorAndTipoAsync(emisorId, tipo);
        if (numeracion is not { Prefijo: { Length: > 0 } })
        {
            throw new InvalidOperationException($"No hay numeración para {tipo}.");
        }

        return numeracion;
    }
}
