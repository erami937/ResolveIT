namespace HelpDesk.Models;

public class Comment
{
    public int Id { get; set; }

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public ICollection<TicketAttachment> Attachments { get; set; } =
        new List<TicketAttachment>();
}
