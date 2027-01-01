using Usuarios.Application.DTOs;

namespace Usuarios.Application.Abstractions;

public interface ISupportTicketService
{
    Task<SupportTicketDto> CreateAsync(
        CreateSupportTicketRequest request,
        SupportTicketActor actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupportTicketDto>> ListAsync(
        SupportTicketActor actor,
        string? status,
        CancellationToken cancellationToken = default);

    Task<SupportTicketDto> UpdateAsync(
        Guid id,
        UpdateSupportTicketRequest request,
        SupportTicketActor actor,
        CancellationToken cancellationToken = default);
}
