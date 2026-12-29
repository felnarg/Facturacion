namespace Facturacion.Shared.Time;

public static class ColombiaTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    public static DateTimeOffset Now()
    {
        return DateTimeOffset.UtcNow.ToOffset(Offset);
    }

    public static DateTimeOffset FromUtc(DateTime utc)
    {
        var utcValue = utc.Kind == DateTimeKind.Utc
            ? utc
            : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return new DateTimeOffset(utcValue).ToOffset(Offset);
    }
}
