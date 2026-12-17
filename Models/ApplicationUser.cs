using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public ICollection<Ticket> EmployeeTickets { get; set; } = new List<Ticket>();

    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public ICollection<TicketHistory> TicketHistories { get; set; } =
        new List<TicketHistory>();

    public ICollection<Notification> Notifications { get; set; } =
        new List<Notification>();

    public ICollection<TicketAttachment> TicketAttachments { get; set; } =
        new List<TicketAttachment>();
}
