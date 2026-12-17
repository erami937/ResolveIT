using HelpDesk.ViewModels.Shared;
using HelpDesk.ViewModels.Notifications;

namespace HelpDesk.ViewModels.Profile;

public sealed class ProfileViewModel
{
    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = "No role";

    public bool IsActive { get; init; }

    public IReadOnlyList<StatCardViewModel> Statistics { get; init; } =
        Array.Empty<StatCardViewModel>();

    public IReadOnlyList<ProfileActivityViewModel> RecentActivity { get; init; } =
        Array.Empty<ProfileActivityViewModel>();

    public IReadOnlyList<NotificationItemViewModel> RecentNotifications { get; init; } =
        Array.Empty<NotificationItemViewModel>();
}

public sealed class ProfileActivityViewModel
{
    public int TicketId { get; init; }

    public string TicketReferenceNumber { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Details { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}
