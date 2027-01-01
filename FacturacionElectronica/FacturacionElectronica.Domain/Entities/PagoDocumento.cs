using FacturacionElectronica.Domain.ValueObjects;

namespace FacturacionElectronica.Domain.Entities
{
    public class PagoDocumento : BaseEntity
    {
        public string MetodoPago { get; private set; } = string.Empty;
        public string PaymentMeansCode { get; private set; } = "10";
        public string PaymentForm { get; private set; } = "1";
        public ValorMonetario Valor { get; private set; }
        public DateTime FechaPago { get; private set; }
        public string Referencia { get; private set; } = string.Empty;
        public string Observaciones { get; private set; } = string.Empty;
        
        // Foreign Key
        public Guid DocumentoId { get; private set; }
        public DocumentoElectronico Documento { get; private set; }

        private PagoDocumento() { }

        public PagoDocumento(
            string metodoPago,
            ValorMonetario valor,
            DateTime fechaPago,
            string referencia,
            Guid documentoId)
        {
            if (string.IsNullOrWhiteSpace(metodoPago))
                throw new ArgumentException("El método de pago es requerido");
            if (valor.Valor <= 0)
                throw new ArgumentException("El valor del pago debe ser mayor a 0");
            if (string.IsNullOrWhiteSpace(referencia))
                throw new ArgumentException("La referencia es requerida");

            MetodoPago = metodoPago;
            Valor = valor;
            FechaPago = fechaPago;
            Referencia = referencia;
            DocumentoId = documentoId;
            Observaciones = string.Empty;
        }

        public void AsignarMedioDian(string paymentForm, string paymentMeansCode)
        {
            PaymentForm = string.IsNullOrWhiteSpace(paymentForm) ? "1" : paymentForm;
            PaymentMeansCode = string.IsNullOrWhiteSpace(paymentMeansCode) ? "10" : paymentMeansCode;
            ActualizarFechaModificacion();
        }

        public void ActualizarObservaciones(string? observaciones)
        {
            Observaciones = observaciones ?? string.Empty;
            ActualizarFechaModificacion();
        }

        public void ActualizarReferencia(string referencia)
        {
            Referencia = referencia ?? string.Empty;
            ActualizarFechaModificacion();
        }
    }
}
