namespace Usuarios.Domain.Constants;

/// <summary>
/// Estados del ciclo de vida de un ticket de soporte.
/// </summary>
public static class SupportTicketStatuses
{
    public const string Abierto = "Abierto";
    public const string EnRevision = "EnRevision";
    public const string Resuelto = "Resuelto";
    public const string Descartado = "Descartado";

    public static readonly IReadOnlyList<string> All =
    [
        Abierto,
        EnRevision,
        Resuelto,
        Descartado
    ];

    public static bool IsKnown(string? status) =>
        status is { Length: > 0 } && All.Contains(status, StringComparer.Ordinal);

    /// <summary>
    /// Transiciones permitidas. El mismo estado se acepta para actualizar notas.
    /// </summary>
    public static bool CanTransition(string current, string next)
    {
        if (!IsKnown(current) || !IsKnown(next))
        {
            return false;
        }

        if (string.Equals(current, next, StringComparison.Ordinal))
        {
            return true;
        }

        return current switch
        {
            Abierto => next is EnRevision or Resuelto or Descartado,
            EnRevision => next is Abierto or Resuelto or Descartado,
            Resuelto => next is EnRevision,
            Descartado => next is Abierto or EnRevision,
            _ => false
        };
    }
}
