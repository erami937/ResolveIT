using System.ComponentModel.DataAnnotations;

namespace HelpDesk.ViewModels.Notifications;

public sealed class NotificationCenterViewModel
{
    public IReadOnlyList<NotificationItemViewModel> Notifications { get; init; } =
        Array.Empty<NotificationItemViewModel>();

    public int Page { get; init; }

    public int TotalPages { get; init; }

    public int UnreadCount { get; init; }
}

public sealed class NotificationItemViewModel
{
    public int Id { get; init; }

    public int TicketId { get; init; }

    public string TicketReferenceNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public bool IsRead { get; init; }

    public DateTime CreatedAt { get; init; }
}

public sealed class MarkNotificationReadInput
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }
}
