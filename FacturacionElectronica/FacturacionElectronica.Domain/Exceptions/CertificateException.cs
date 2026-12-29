namespace FacturacionElectronica.Domain.Exceptions;

public sealed class CertificateException : InvalidOperationException
{
    public CertificateException(string message) : base(message)
    {
    }

    public CertificateException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
