using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Usuarios.Domain.Constants;
using Usuarios.Domain.Entities;

namespace Usuarios.Infrastructure.Data.Configurations;

public sealed class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> builder)
    {
        builder.ToTable("SupportTickets");

        builder.HasKey(ticket => ticket.Id);

        builder.Property(ticket => ticket.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(ticket => ticket.TicketNumber)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(ticket => new { ticket.TenantId, ticket.TicketNumber })
            .IsUnique();

        builder.HasIndex(ticket => ticket.TenantId);
        builder.HasIndex(ticket => ticket.UserId);
        builder.HasIndex(ticket => ticket.Status);
        builder.HasIndex(ticket => ticket.CreatedAtUtc);

        builder.Property(ticket => ticket.UserId)
            .IsRequired();

        builder.Property(ticket => ticket.UserEmail)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(ticket => ticket.UserName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(ticket => ticket.Route)
            .HasMaxLength(SupportTicket.MaxRouteLength)
            .IsRequired();

        builder.Property(ticket => ticket.Description)
            .HasMaxLength(SupportTicket.MaxDescriptionLength)
            .IsRequired();

        builder.Property(ticket => ticket.Status)
            .HasMaxLength(20)
            .HasDefaultValue(SupportTicketStatuses.Abierto)
            .IsRequired();

        builder.Property(ticket => ticket.ResolutionNotes)
            .HasMaxLength(SupportTicket.MaxResolutionNotesLength);

        builder.Property(ticket => ticket.CreatedAtUtc)
            .IsRequired();

        builder.Property(ticket => ticket.UpdatedAtUtc)
            .IsRequired();
    }
}
