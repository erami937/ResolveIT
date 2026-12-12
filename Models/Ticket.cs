namespace HelpDesk.Models;

public class Ticket
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.New;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public string EmployeeId { get; set; } = string.Empty;

    public ApplicationUser Employee { get; set; } = null!;

    public string? TechnicianId { get; set; }

    public ApplicationUser? Technician { get; set; }

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
