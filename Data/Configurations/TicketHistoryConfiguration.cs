using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HelpDesk.Data.Configurations;

public class TicketHistoryConfiguration
    : IEntityTypeConfiguration<TicketHistory>
{
    public void Configure(EntityTypeBuilder<TicketHistory> builder)
    {
        builder.Property(history => history.Action)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(history => history.Details)
            .HasMaxLength(1000)
            .IsRequired();

        builder.HasOne(history => history.Ticket)
            .WithMany(ticket => ticket.Histories)
            .HasForeignKey(history => history.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(history => history.User)
            .WithMany(user => user.TicketHistories)
            .HasForeignKey(history => history.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(history => new
        {
            history.TicketId,
            history.CreatedAt
        });
    }
}
