using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HelpDesk.Data.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.Property(ticket => ticket.ReferenceNumber)
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(ticket => ticket.ReferenceNumber)
            .IsUnique();

        builder.Property(ticket => ticket.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(ticket => ticket.Description)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(ticket => ticket.Priority)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(ticket => ticket.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne(ticket => ticket.Category)
            .WithMany(category => category.Tickets)
            .HasForeignKey(ticket => ticket.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ticket => ticket.Employee)
            .WithMany(user => user.EmployeeTickets)
            .HasForeignKey(ticket => ticket.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ticket => ticket.Technician)
            .WithMany(user => user.AssignedTickets)
            .HasForeignKey(ticket => ticket.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ticket => ticket.EmployeeId);
        builder.HasIndex(ticket => ticket.TechnicianId);
        builder.HasIndex(ticket => new { ticket.Status, ticket.CreatedAt });
        builder.HasIndex(ticket => ticket.CategoryId);
    }
}
