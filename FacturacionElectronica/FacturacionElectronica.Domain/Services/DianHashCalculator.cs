using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Facturacion.Shared.Time;

namespace FacturacionElectronica.Domain.Services;

/// <summary>
/// Cálculos SHA-384 exigidos por el Anexo Técnico FEV v1.9 y el Anexo DEE POS v1.0.
/// </summary>
public static class DianHashCalculator
{
    public const string CodigoIva = "01";
    public const string CodigoInc = "04";
    public const string CodigoIca = "03";

    public static string FormatAmount(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    public static string FormatIssueDate(DateTime fechaEmision)
    {
        var colombia = ToColombia(fechaEmision);
        return colombia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static string FormatIssueTime(DateTime fechaEmision)
    {
        var colombia = ToColombia(fechaEmision);
        return colombia.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "-05:00";
    }

    public static string ComputeCufe(
        string numFac,
        DateTime fechaEmision,
        decimal valFac,
        decimal valIva,
        decimal valInc,
        decimal valIca,
        decimal valTot,
        string nitOfe,
        string numAdq,
        string claveTecnica,
        string tipoAmbiente)
    {
        if (claveTecnica is not { Length: > 0 })
        {
            throw new ArgumentException("La clave técnica es obligatoria para calcular el CUFE.", nameof(claveTecnica));
        }

        return HashSha384(BuildCufeCudeSeed(
            numFac, fechaEmision, valFac, valIva, valInc, valIca, valTot, nitOfe, numAdq, claveTecnica, tipoAmbiente));
    }

    public static string ComputeCude(
        string numDoc,
        DateTime fechaEmision,
        decimal valFac,
        decimal valIva,
        decimal valInc,
        decimal valIca,
        decimal valTot,
        string nitOfe,
        string numAdq,
        string pinSoftware,
        string tipoAmbiente)
    {
        if (pinSoftware is not { Length: > 0 })
        {
            throw new ArgumentException("El PIN del software es obligatorio para calcular el CUDE.", nameof(pinSoftware));
        }

        return HashSha384(BuildCufeCudeSeed(
            numDoc, fechaEmision, valFac, valIva, valInc, valIca, valTot, nitOfe, numAdq, pinSoftware, tipoAmbiente));
    }

    public static string ComputeSoftwareSecurityCode(string softwareId, string pin, string numeroDocumento)
    {
        if (softwareId is not { Length: > 0 } || pin is not { Length: > 0 } || numeroDocumento is not { Length: > 0 })
        {
            throw new ArgumentException("SoftwareId, PIN y número de documento son obligatorios para SoftwareSecurityCode.");
        }

        return HashSha384(softwareId + pin + numeroDocumento);
    }

    public static string BuildCufeCudeSeed(
        string numero,
        DateTime fechaEmision,
        decimal valFac,
        decimal valIva,
        decimal valInc,
        decimal valIca,
        decimal valTot,
        string nitOfe,
        string numAdq,
        string claveOPin,
        string tipoAmbiente)
    {
        return string.Concat(
            numero,
            FormatIssueDate(fechaEmision),
            FormatIssueTime(fechaEmision),
            FormatAmount(valFac),
            CodigoIva,
            FormatAmount(valIva),
            CodigoInc,
            FormatAmount(valInc),
            CodigoIca,
            FormatAmount(valIca),
            FormatAmount(valTot),
            nitOfe,
            numAdq,
            claveOPin,
            tipoAmbiente);
    }

    public static string HashSha384(string input)
    {
        var bytes = SHA384.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static DateTimeOffset ToColombia(DateTime fechaEmision)
    {
        if (fechaEmision.Kind == DateTimeKind.Utc)
        {
            return ColombiaTime.FromUtc(fechaEmision);
        }

        if (fechaEmision.Kind == DateTimeKind.Local)
        {
            return new DateTimeOffset(fechaEmision).ToOffset(ColombiaTime.Offset);
        }

        return new DateTimeOffset(DateTime.SpecifyKind(fechaEmision, DateTimeKind.Unspecified), ColombiaTime.Offset);
    }
}
