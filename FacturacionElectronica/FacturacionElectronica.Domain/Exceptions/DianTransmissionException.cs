namespace FacturacionElectronica.Domain.Exceptions;

public sealed class DianTransmissionException : InvalidOperationException
{
    public bool IsConnectivityFailure { get; }

    public DianTransmissionException(string message, bool isConnectivityFailure = false)
        : base(message)
    {
        IsConnectivityFailure = isConnectivityFailure;
    }

    public DianTransmissionException(string message, Exception innerException, bool isConnectivityFailure = false)
        : base(message, innerException)
    {
        IsConnectivityFailure = isConnectivityFailure;
    }
}
