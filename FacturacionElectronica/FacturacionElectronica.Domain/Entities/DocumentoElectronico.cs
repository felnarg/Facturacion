using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.ValueObjects;

namespace FacturacionElectronica.Domain.Entities
{
    public class DocumentoElectronico : BaseEntity
    {
        public string NumeroDocumento { get; private set; }
        public TipoDocumento TipoDocumento { get; private set; }
        public EstadoDocumento Estado { get; private set; }
        public DateTime FechaEmision { get; private set; }
        public DateTime FechaVencimiento { get; private set; }
        public DateTime? FechaEntrega { get; private set; }
        public string Observaciones { get; private set; } = string.Empty;
        public string Cufe { get; private set; } = string.Empty;
        public string QrCode { get; private set; } = string.Empty;
        public string XmlContent { get; private set; } = string.Empty;
        public string XmlFirmado { get; private set; } = string.Empty;
        public string RespuestaDian { get; private set; } = string.Empty;
        public DateTime? FechaTransmision { get; private set; }
        public DateTime? FechaRespuesta { get; private set; }
        
        // Valores monetarios
        public ValorMonetario Subtotal { get; private set; }
        public ValorMonetario TotalDescuentos { get; private set; }
        public ValorMonetario TotalImpuestos { get; private set; }
        public ValorMonetario Total { get; private set; }
        public ValorMonetario TotalPagado { get; private set; }
        public ValorMonetario SaldoPendiente { get; private set; }
        
        // Foreign Keys
        public string EmisorId { get; private set; }
        public Emisor Emisor { get; private set; }
        
        public string ClienteId { get; private set; }
        public Cliente Cliente { get; private set; }

        public Guid? SaleId { get; private set; }
        public string RequestedDocumentType { get; private set; } = string.Empty;
        public string PaymentForm { get; private set; } = "1";
        public string PaymentMeansCode { get; private set; } = "10";
        public string InvoiceTypeCode { get; private set; } = "01";
        public string TipoAmbiente { get; private set; } = "2";
        public string TrackId { get; private set; } = string.Empty;
        public string ZipKey { get; private set; } = string.Empty;
        public string CodigoEstadoDian { get; private set; } = string.Empty;
        public string ApplicationResponseXml { get; private set; } = string.Empty;
        public string AttachedDocumentXml { get; private set; } = string.Empty;
        public string PdfBase64 { get; private set; } = string.Empty;
        public Guid? DocumentoReferenciaId { get; private set; }
        public string NumeroDocumentoReferencia { get; private set; } = string.Empty;
        public string UuidDocumentoReferencia { get; private set; } = string.Empty;
        public DateTime? FechaDocumentoReferencia { get; private set; }
        public string CodigoDiscrepancia { get; private set; } = string.Empty;
        public string DescripcionDiscrepancia { get; private set; } = string.Empty;
        public DateTime? FechaLimiteContingencia { get; private set; }
        public int IntentosTransmision { get; private set; }
        public string CajaCodigo { get; private set; } = string.Empty;
        public string CajeroNombre { get; private set; } = string.Empty;
        public string PuntoVentaNombre { get; private set; } = string.Empty;
        
        // Navegación
        private readonly List<ItemDocumento> _items = new();
        public IReadOnlyCollection<ItemDocumento> Items => _items.AsReadOnly();
        
        private readonly List<ImpuestoDocumento> _impuestos = new();
        public IReadOnlyCollection<ImpuestoDocumento> Impuestos => _impuestos.AsReadOnly();
        
        private readonly List<PagoDocumento> _pagos = new();
        public IReadOnlyCollection<PagoDocumento> Pagos => _pagos.AsReadOnly();
        
        private readonly List<EventoDocumento> _eventos = new();
        public IReadOnlyCollection<EventoDocumento> Eventos => _eventos.AsReadOnly();

        private DocumentoElectronico() { }

        public DocumentoElectronico(
            string numeroDocumento,
            TipoDocumento tipoDocumento,
            DateTime fechaEmision,
            DateTime fechaVencimiento,
            string emisorId,
            string clienteId)
        {
            if (string.IsNullOrWhiteSpace(numeroDocumento))
                throw new ArgumentException("El número de documento es requerido");
            if (string.IsNullOrWhiteSpace(emisorId))
                throw new ArgumentException("El ID del emisor es requerido");
            if (string.IsNullOrWhiteSpace(clienteId))
                throw new ArgumentException("El ID del cliente es requerido");
            if (fechaVencimiento < fechaEmision)
                throw new ArgumentException("La fecha de vencimiento no puede ser anterior a la fecha de emisión");

            NumeroDocumento = numeroDocumento;
            TipoDocumento = tipoDocumento;
            Estado = EstadoDocumento.Pendiente;
            RequestedDocumentType = tipoDocumento == Enums.TipoDocumento.DocumentoEquivalentePos ? "POS" : "FEV";
            InvoiceTypeCode = Services.DianDocumentCatalog.ResolveInvoiceTypeCode(tipoDocumento);
            FechaEmision = fechaEmision;
            FechaVencimiento = fechaVencimiento;
            EmisorId = emisorId;
            ClienteId = clienteId;
            
            // Inicializar valores monetarios
            Subtotal = new ValorMonetario(0);
            TotalDescuentos = new ValorMonetario(0);
            TotalImpuestos = new ValorMonetario(0);
            Total = new ValorMonetario(0);
            TotalPagado = new ValorMonetario(0);
            SaldoPendiente = new ValorMonetario(0);
        }

        public void VincularVenta(
            Guid saleId,
            string requestedDocumentType,
            string paymentForm,
            string paymentMeansCode)
        {
            if (saleId == Guid.Empty)
                throw new ArgumentException("El SaleId es requerido");

            SaleId = saleId;
            RequestedDocumentType = string.IsNullOrWhiteSpace(requestedDocumentType) ? "POS" : requestedDocumentType.Trim().ToUpperInvariant();
            PaymentForm = string.IsNullOrWhiteSpace(paymentForm) ? "1" : paymentForm;
            PaymentMeansCode = string.IsNullOrWhiteSpace(paymentMeansCode) ? "10" : paymentMeansCode;
            Estado = EstadoDocumento.Borrador;
            AgregarEvento("Venta vinculada", $"Documento creado desde la venta {saleId}");
        }

        public void AgregarItem(ItemDocumento item)
        {
            _items.Add(item);
            RecalcularTotales();
            AgregarEvento("Item agregado", $"Se agregó el item: {item.Descripcion}");
        }

        public void AgregarImpuesto(ImpuestoDocumento impuesto)
        {
            _impuestos.Add(impuesto);
            RecalcularTotales();
            AgregarEvento("Impuesto agregado", $"Se agregó impuesto: {impuesto.TipoImpuesto}");
        }

        public void AgregarPago(PagoDocumento pago)
        {
            _pagos.Add(pago);
            RecalcularPagos();
            AgregarEvento("Pago registrado", $"Pago de {pago.Valor.Valor} {pago.Valor.Moneda}");
        }

        private void RecalcularTotales()
        {
            var descuentos = _items.Sum(i => i.Descuento?.Valor ?? 0);
            var subtotalNeto = _items.Sum(i => i.ValorTotal.Valor);
            var impuestos = _impuestos.Sum(i => i.Valor.Valor);

            Subtotal = new ValorMonetario(subtotalNeto + descuentos);
            TotalDescuentos = new ValorMonetario(descuentos);
            TotalImpuestos = new ValorMonetario(impuestos);
            Total = new ValorMonetario(subtotalNeto + impuestos);
            SaldoPendiente = new ValorMonetario(Total.Valor - TotalPagado.Valor);

            ActualizarFechaModificacion();
        }

        private void RecalcularPagos()
        {
            TotalPagado = new ValorMonetario(_pagos.Sum(p => p.Valor.Valor));
            SaldoPendiente = new ValorMonetario(Total.Valor - TotalPagado.Valor);
            
            if (SaldoPendiente.Valor <= 0 && Estado == EstadoDocumento.Aceptado)
            {
                Estado = EstadoDocumento.Transmitido;
                AgregarEvento("Documento pagado", "El documento ha sido completamente pagado");
            }

            ActualizarFechaModificacion();
        }

        public void MarcarComoGenerado(string xmlContent)
        {
            if (Estado is not (EstadoDocumento.Pendiente or EstadoDocumento.Borrador or EstadoDocumento.Generado
                or EstadoDocumento.Firmado or EstadoDocumento.Rechazado or EstadoDocumento.PendienteContingencia
                or EstadoDocumento.ContingenciaDian or EstadoDocumento.Contingencia))
                throw new InvalidOperationException("El documento no puede regenerarse en el estado actual");

            XmlContent = xmlContent;
            Estado = EstadoDocumento.Generado;
            AgregarEvento("Documento generado", "XML generado correctamente");
        }

        public void MarcarComoFirmado(string xmlFirmado, string cufe)
        {
            if (Estado is not (EstadoDocumento.Generado or EstadoDocumento.Firmado))
                throw new InvalidOperationException("Solo documentos generados pueden ser firmados");

            if (xmlFirmado is not { Length: > 0 } || !xmlFirmado.Contains("SignatureValue", StringComparison.Ordinal))
                throw new InvalidOperationException("El XML firmado es inválido o no contiene la firma digital");

            XmlFirmado = xmlFirmado;
            Cufe = string.IsNullOrWhiteSpace(cufe) ? string.Empty : cufe;
            Estado = EstadoDocumento.Firmado;
            AgregarEvento("Documento firmado", $"CUFE generado: {Cufe}");
        }

        public void MarcarComoTransmitido(DateTime fechaTransmision)
        {
            if (Estado is not (EstadoDocumento.Firmado or EstadoDocumento.Validado or EstadoDocumento.PendienteContingencia
                or EstadoDocumento.ContingenciaDian or EstadoDocumento.Contingencia or EstadoDocumento.Rechazado
                or EstadoDocumento.Transmitido))
                throw new InvalidOperationException("Solo documentos firmados, en contingencia o rechazados pueden ser transmitidos");

            FechaTransmision = fechaTransmision;
            Estado = EstadoDocumento.Transmitido;
            AgregarEvento("Documento transmitido", "Transmitido a la DIAN");
        }

        public void ProcesarRespuestaDian(string respuesta, bool aceptado, DateTime fechaRespuesta)
        {
            RespuestaDian = respuesta;
            FechaRespuesta = fechaRespuesta;
            Estado = aceptado ? EstadoDocumento.Aceptado : EstadoDocumento.Rechazado;
            
            var evento = aceptado ? "Documento aceptado" : "Documento rechazado";
            AgregarEvento(evento, respuesta);
        }

        public void MarcarComoContingencia()
        {
            MarcarPendienteContingencia("04", DateTime.UtcNow.AddHours(48));
        }

        public void AsignarTipoFactura(string invoiceTypeCode, string tipoAmbiente)
        {
            InvoiceTypeCode = string.IsNullOrWhiteSpace(invoiceTypeCode) ? InvoiceTypeCode : invoiceTypeCode;
            TipoAmbiente = string.IsNullOrWhiteSpace(tipoAmbiente) ? TipoAmbiente : tipoAmbiente;
            ActualizarFechaModificacion();
        }

        public void AsignarDatosPos(string cajaCodigo, string cajeroNombre, string puntoVentaNombre)
        {
            CajaCodigo = cajaCodigo ?? string.Empty;
            CajeroNombre = cajeroNombre ?? string.Empty;
            PuntoVentaNombre = puntoVentaNombre ?? string.Empty;
            ActualizarFechaModificacion();
        }

        public void VincularDocumentoReferencia(
            Guid documentoReferenciaId,
            string numeroDocumentoReferencia,
            string uuidDocumentoReferencia,
            DateTime fechaDocumentoReferencia,
            string codigoDiscrepancia,
            string descripcionDiscrepancia)
        {
            if (documentoReferenciaId == Guid.Empty)
                throw new ArgumentException("El documento de referencia es requerido");
            if (numeroDocumentoReferencia is not { Length: > 0 })
                throw new ArgumentException("El número del documento de referencia es requerido");
            if (uuidDocumentoReferencia is not { Length: > 0 })
                throw new ArgumentException("El CUFE/CUDE del documento de referencia es requerido");

            DocumentoReferenciaId = documentoReferenciaId;
            NumeroDocumentoReferencia = numeroDocumentoReferencia;
            UuidDocumentoReferencia = uuidDocumentoReferencia;
            FechaDocumentoReferencia = fechaDocumentoReferencia;
            CodigoDiscrepancia = string.IsNullOrWhiteSpace(codigoDiscrepancia) ? "2" : codigoDiscrepancia;
            DescripcionDiscrepancia = string.IsNullOrWhiteSpace(descripcionDiscrepancia)
                ? "Anulación del documento electrónico"
                : descripcionDiscrepancia;
            ActualizarFechaModificacion();
            AgregarEvento("Documento referenciado", $"Referencia {numeroDocumentoReferencia}");
        }

        public void RegistrarResultadoDian(
            string respuesta,
            bool aceptado,
            DateTime fechaRespuesta,
            string? trackId,
            string? zipKey,
            string? codigoEstado,
            string? applicationResponseXml)
        {
            RespuestaDian = respuesta ?? string.Empty;
            FechaRespuesta = fechaRespuesta;
            TrackId = trackId ?? TrackId;
            ZipKey = zipKey ?? ZipKey;
            CodigoEstadoDian = codigoEstado ?? CodigoEstadoDian;
            ApplicationResponseXml = applicationResponseXml ?? ApplicationResponseXml;
            Estado = aceptado ? EstadoDocumento.Aceptado : EstadoDocumento.Rechazado;
            AgregarEvento(aceptado ? "Documento aceptado" : "Documento rechazado", RespuestaDian);
        }

        public void MarcarPendienteContingencia(string invoiceTypeCode, DateTime fechaLimite)
        {
            InvoiceTypeCode = string.IsNullOrWhiteSpace(invoiceTypeCode) ? "04" : invoiceTypeCode;
            FechaLimiteContingencia = fechaLimite;
            Estado = InvoiceTypeCode == "03"
                ? EstadoDocumento.Contingencia
                : EstadoDocumento.ContingenciaDian;
            if (InvoiceTypeCode != "03")
            {
                Estado = EstadoDocumento.PendienteContingencia;
            }

            AgregarEvento("Modo contingencia", $"Documento en contingencia tipo {InvoiceTypeCode}. Límite {fechaLimite:O}");
        }

        public void RegistrarIntentoTransmision()
        {
            IntentosTransmision++;
            ActualizarFechaModificacion();
        }

        public void MarcarContingenciaVencida()
        {
            Estado = EstadoDocumento.ContingenciaVencida;
            AgregarEvento("Contingencia vencida", "Se superó la ventana de 48 horas para transmitir a la DIAN");
        }

        public bool EstaEnVentanaContingencia(DateTime utcNow) =>
            FechaLimiteContingencia is { } limite && utcNow <= limite &&
            Estado is EstadoDocumento.PendienteContingencia or EstadoDocumento.ContingenciaDian or EstadoDocumento.Contingencia;

        public void GuardarArtefactos(string pdfBase64, string attachedDocumentXml)
        {
            PdfBase64 = pdfBase64 ?? string.Empty;
            AttachedDocumentXml = attachedDocumentXml ?? string.Empty;
            ActualizarFechaModificacion();
        }

        public void PermitirRegeneracionDesdeBorrador()
        {
            if (Estado is EstadoDocumento.Borrador or EstadoDocumento.Pendiente or EstadoDocumento.Generado or EstadoDocumento.Firmado
                or EstadoDocumento.Rechazado or EstadoDocumento.PendienteContingencia or EstadoDocumento.ContingenciaDian
                or EstadoDocumento.Contingencia)
            {
                if (Estado != EstadoDocumento.Borrador && Estado != EstadoDocumento.Pendiente)
                {
                    Estado = EstadoDocumento.Borrador;
                }
            }
        }

        private void AgregarEvento(string tipo, string descripcion)
        {
            _eventos.Add(new EventoDocumento(Id, tipo, descripcion));
        }

        public void ActualizarObservaciones(string? observaciones)
        {
            Observaciones = observaciones ?? string.Empty;
            ActualizarFechaModificacion();
        }

        public void ActualizarFechaEntrega(DateTime fechaEntrega)
        {
            FechaEntrega = fechaEntrega;
            ActualizarFechaModificacion();
            AgregarEvento("Fecha entrega actualizada", $"Nueva fecha: {fechaEntrega:yyyy-MM-dd}");
        }

        public void GenerarQrCode(string qrContent)
        {
            QrCode = qrContent;
            ActualizarFechaModificacion();
            AgregarEvento("QR generado", "Código QR generado correctamente");
        }
    }
}