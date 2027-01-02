using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.DTOs;
using FacturacionElectronica.Application.Services;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.ValueObjects;
using FacturacionElectronica.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;

namespace FacturacionElectronica.API.Controllers;

[ApiController]
[Route("api/documentoselectronicos")]
public class DocumentoElectronicoController : ControllerBase
{
    private readonly IDocumentoElectronicoRepository _documentoRepository;
    private readonly IEmisorRepository _emisorRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly INumeracionDocumentoRepository _numeracionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDocumentEmissionService _emissionService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<DocumentoElectronicoController> _logger;

    public DocumentoElectronicoController(
        IDocumentoElectronicoRepository documentoRepository,
        IEmisorRepository emisorRepository,
        IClienteRepository clienteRepository,
        INumeracionDocumentoRepository numeracionRepository,
        IUnitOfWork unitOfWork,
        IDocumentEmissionService emissionService,
        ITenantContext tenantContext,
        ILogger<DocumentoElectronicoController> logger)
    {
        _documentoRepository = documentoRepository;
        _emisorRepository = emisorRepository;
        _clienteRepository = clienteRepository;
        _numeracionRepository = numeracionRepository;
        _unitOfWork = unitOfWork;
        _emissionService = emissionService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    [HttpGet("health")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IActionResult Health() => Ok(new { status = "ok", timestamp = DateTime.UtcNow });

    [HttpPost]
    public async Task<IActionResult> CrearDocumento([FromBody] CrearDocumentoElectronicoDTO dto)
    {
        try
        {
            if (_tenantContext is not { HasTenant: true })
                return Unauthorized("El token no contiene tenant_id.");

            var emisor = await _emisorRepository.GetByNitAsync(_tenantContext.TenantId);
            if (emisor is not { Codigo: { Length: > 0 } })
                return NotFound("No se encontró el emisor del tenant autenticado.");

            var cliente = await _clienteRepository.GetByIdentificacionAsync(dto.ClienteId);
            if (cliente is not { Codigo: { Length: > 0 } })
                return NotFound($"No se encontró el cliente con identificación: {dto.ClienteId}");

            var numeracion = await _numeracionRepository.GetActivaByEmisorAndTipoAsync(emisor.Codigo, dto.TipoDocumento);
            if (numeracion is not { Prefijo: { Length: > 0 } })
                return NotFound($"No se encontró numeración activa para: {dto.TipoDocumento}");

            var documento = new DocumentoElectronico(
                numeracion.ObtenerSiguienteNumero(),
                dto.TipoDocumento,
                dto.FechaEmision,
                dto.FechaVencimiento,
                emisor.Codigo,
                cliente.Codigo);

            if (dto.Observaciones is { Length: > 0 })
                documento.ActualizarObservaciones(dto.Observaciones);

            var orden = 1;
            foreach (var itemDto in dto.Items)
            {
                var item = new ItemDocumento(
                    orden++,
                    itemDto.Codigo,
                    itemDto.Descripcion,
                    itemDto.Cantidad,
                    itemDto.UnidadMedida,
                    new ValorMonetario(itemDto.ValorUnitario.Valor, itemDto.ValorUnitario.Moneda),
                    documento.Id);
                if (itemDto.Descuento != null)
                    item.AplicarDescuento(new ValorMonetario(itemDto.Descuento.Valor, itemDto.Descuento.Moneda));
                documento.AgregarItem(item);
            }

            foreach (var imp in dto.Impuestos)
            {
                documento.AgregarImpuesto(new ImpuestoDocumento(
                    imp.TipoImpuesto,
                    imp.Porcentaje,
                    new ValorMonetario(imp.BaseGravable.Valor, imp.BaseGravable.Moneda),
                    imp.CodigoTributo,
                    imp.NombreTributo,
                    documento.Id));
            }

            await _documentoRepository.AddAsync(documento);
            await _unitOfWork.SaveChangesAsync();

            var emitido = await _emissionService.EmitAsync(documento.Id);
            return CreatedAtAction(nameof(GetById), new { id = emitido.Id }, MapToDto(emitido));
        }
        catch (CertificateException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando documento electrónico");
            return BadRequest(new { error = ex.Message, details = ex.InnerException?.Message });
        }
    }

    [HttpPost("{id:guid}/emitir")]
    public async Task<IActionResult> Emitir(Guid id)
    {
        try
        {
            var documento = await _emissionService.EmitAsync(id);
            return Ok(MapToDto(documento));
        }
        catch (CertificateException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id}/retransmitir")]
    public async Task<IActionResult> Retransmitir(Guid id)
    {
        try
        {
            var documento = await _emissionService.RetransmitAsync(id);
            return Ok(MapToDto(documento));
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id:guid}/contingencia")]
    public async Task<IActionResult> RegistrarContingencia(Guid id, [FromBody] ContingenciaRequest request)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is not { Id: var found } || found == Guid.Empty)
            return NotFound();

        var tipo = request?.Tipo == "03" ? "03" : "04";
        documento.MarcarPendienteContingencia(tipo, DateTime.UtcNow.AddHours(48));
        await _unitOfWork.SaveChangesAsync();
        return Ok(MapToDto(documento));
    }

    [HttpPost("notas")]
    public async Task<IActionResult> EmitirNota([FromBody] IssueNoteRequest request)
    {
        try
        {
            var nota = await _emissionService.IssueNoteAsync(request);
            return Ok(MapToDto(nota));
        }
        catch (CertificateException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id}/xml")]
    public async Task<IActionResult> DescargarXml(Guid id)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is null) return NotFound();
        var xml = documento.XmlFirmado is { Length: > 0 } ? documento.XmlFirmado : documento.XmlContent;
        if (xml is not { Length: > 0 }) return NotFound("El documento no tiene XML generado.");
        return File(System.Text.Encoding.UTF8.GetBytes(xml), "application/xml", $"{documento.NumeroDocumento}.xml");
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> DescargarPdf(Guid id)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is null) return NotFound();
        if (documento.PdfBase64 is not { Length: > 0 })
            return NotFound("El documento no tiene PDF generado.");
        return File(Convert.FromBase64String(documento.PdfBase64), "application/pdf", $"{documento.NumeroDocumento}.pdf");
    }

    [HttpGet("{id:guid}/attacheddocument")]
    public async Task<IActionResult> DescargarAttachedDocument(Guid id)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is null) return NotFound();
        if (documento.AttachedDocumentXml is not { Length: > 0 })
            return NotFound("El documento no tiene AttachedDocument.");
        return File(System.Text.Encoding.UTF8.GetBytes(documento.AttachedDocumentXml), "application/xml", $"{documento.NumeroDocumento}-attached.xml");
    }

    [HttpGet("{id:guid}/tirilla")]
    public async Task<IActionResult> Tirilla(Guid id)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is null) return NotFound();
        var emisor = await _emisorRepository.GetByNitAsync(documento.EmisorId);
        var cliente = await _clienteRepository.GetByIdentificacionAsync(documento.ClienteId);
        if (emisor is null || cliente is null) return NotFound();
        var numeracion = await _numeracionRepository.GetByEmisorAndTipoAsync(emisor.Codigo, documento.TipoDocumento);
        return Ok(PdfGeneratorService.BuildThermalReceipt(documento, emisor, cliente, numeracion));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var documento = await _documentoRepository.GetWithAllAsync(id);
        if (documento is null) return NotFound();
        return Ok(MapToDto(documento));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var documentos = await _documentoRepository.GetAllAsync();
        var list = documentos.Select(MapToDto).ToList();
        return Ok(new { total = list.Count, page, pageSize, data = list.Skip((page - 1) * pageSize).Take(pageSize) });
    }

    [HttpGet("by-sale/{saleId:guid}")]
    public async Task<IActionResult> GetBySaleId(Guid saleId)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var documento = await _documentoRepository.GetBySaleIdAsync(saleId);
        if (documento is null)
        {
            return Accepted(new
            {
                status = "Generating",
                saleId,
                message = "El documento electrónico se está generando."
            });
        }

        return Ok(MapToDto(documento));
    }

    [HttpGet("contingencia")]
    public async Task<IActionResult> ListarContingencia()
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var documentos = await _documentoRepository.GetAllAsync();
        var pendientes = documentos.Where(d =>
            d.Estado is EstadoDocumento.PendienteContingencia or EstadoDocumento.ContingenciaDian or EstadoDocumento.Contingencia);
        return Ok(pendientes.Select(MapToDto));
    }

    private static DocumentoElectronicoDTO MapToDto(DocumentoElectronico d) => new()
    {
        Id = d.Id,
        NumeroDocumento = d.NumeroDocumento,
        TipoDocumento = d.TipoDocumento,
        Estado = d.Estado,
        FechaEmision = d.FechaEmision,
        FechaVencimiento = d.FechaVencimiento,
        FechaEntrega = d.FechaEntrega,
        Observaciones = d.Observaciones,
        Cufe = d.Cufe,
        QrCode = d.QrCode,
        RespuestaDian = d.RespuestaDian,
        FechaTransmision = d.FechaTransmision,
        FechaRespuesta = d.FechaRespuesta,
        EmisorId = d.EmisorId,
        ClienteId = d.ClienteId,
        SaleId = d.SaleId,
        RequestedDocumentType = d.RequestedDocumentType,
        PaymentForm = d.PaymentForm,
        PaymentMeansCode = d.PaymentMeansCode,
        InvoiceTypeCode = d.InvoiceTypeCode,
        TrackId = d.TrackId,
        ZipKey = d.ZipKey,
        CodigoEstadoDian = d.CodigoEstadoDian,
        FechaLimiteContingencia = d.FechaLimiteContingencia,
        DocumentoReferenciaId = d.DocumentoReferenciaId,
        Subtotal = new ValorMonetarioDTO { Valor = d.Subtotal.Valor, Moneda = d.Subtotal.Moneda },
        TotalDescuentos = new ValorMonetarioDTO { Valor = d.TotalDescuentos.Valor, Moneda = d.TotalDescuentos.Moneda },
        TotalImpuestos = new ValorMonetarioDTO { Valor = d.TotalImpuestos.Valor, Moneda = d.TotalImpuestos.Moneda },
        Total = new ValorMonetarioDTO { Valor = d.Total.Valor, Moneda = d.Total.Moneda },
        TotalPagado = new ValorMonetarioDTO { Valor = d.TotalPagado.Valor, Moneda = d.TotalPagado.Moneda },
        SaldoPendiente = new ValorMonetarioDTO { Valor = d.SaldoPendiente.Valor, Moneda = d.SaldoPendiente.Moneda },
        Items = d.Items.Select(i => new ItemDocumentoDTO
        {
            Id = i.Id,
            Orden = i.Orden,
            Codigo = i.Codigo,
            Descripcion = i.Descripcion,
            CodigoEstandar = i.CodigoEstandar,
            Cantidad = i.Cantidad,
            UnidadMedida = i.UnidadMedida,
            ValorUnitario = new ValorMonetarioDTO { Valor = i.ValorUnitario.Valor, Moneda = i.ValorUnitario.Moneda },
            ValorTotal = new ValorMonetarioDTO { Valor = i.ValorTotal.Valor, Moneda = i.ValorTotal.Moneda },
            Descuento = i.Descuento != null ? new ValorMonetarioDTO { Valor = i.Descuento.Valor, Moneda = i.Descuento.Moneda } : null,
            Observaciones = i.Observaciones
        }).ToList(),
        Impuestos = d.Impuestos.Select(i => new ImpuestoDocumentoDTO
        {
            Id = i.Id,
            TipoImpuesto = i.TipoImpuesto,
            Porcentaje = i.Porcentaje,
            BaseGravable = new ValorMonetarioDTO { Valor = i.BaseGravable.Valor, Moneda = i.BaseGravable.Moneda },
            Valor = new ValorMonetarioDTO { Valor = i.Valor.Valor, Moneda = i.Valor.Moneda },
            CodigoTributo = i.CodigoTributo,
            NombreTributo = i.NombreTributo
        }).ToList(),
        Pagos = d.Pagos.Select(p => new PagoDocumentoDTO
        {
            Id = p.Id,
            MetodoPago = p.MetodoPago,
            Valor = new ValorMonetarioDTO { Valor = p.Valor.Valor, Moneda = p.Valor.Moneda },
            FechaPago = p.FechaPago,
            Referencia = p.Referencia,
            Observaciones = p.Observaciones
        }).ToList(),
        Eventos = d.Eventos.Select(e => new EventoDocumentoDTO
        {
            Id = e.Id,
            TipoEvento = e.TipoEvento,
            Descripcion = e.Descripcion,
            Detalles = e.Detalles,
            Usuario = e.Usuario,
            FechaCreacion = e.FechaCreacion
        }).ToList()
    };
}

public sealed class ContingenciaRequest
{
    public string Tipo { get; set; } = "04";
}
