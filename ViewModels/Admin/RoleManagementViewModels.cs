using System.ComponentModel.DataAnnotations;
using HelpDesk.ViewModels.Tickets;

namespace HelpDesk.ViewModels.Admin;

public sealed class RoleManagementViewModel
{
    public IReadOnlyList<UserRoleViewModel> Users { get; init; } =
        Array.Empty<UserRoleViewModel>();
}

public sealed class UserRoleViewModel
{
    public string UserId { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string CurrentRole { get; init; } = string.Empty;
}

public sealed class RoleAssignmentInput
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string RoleName { get; set; } = string.Empty;
}

public sealed class AdminDashboardViewModel
{
    public int TotalUsers { get; init; }

    public int ActiveUsers { get; init; }

    public int InactiveUsers { get; init; }

    public int TotalEmployees { get; init; }

    public int TotalTechnicians { get; init; }

    public int TotalTickets { get; init; }

    public int OpenTickets { get; init; }

    public int InProgressTickets { get; init; }

    public int ResolvedTickets { get; init; }

    public int UnassignedTickets { get; init; }

    public IReadOnlyList<PriorityCountViewModel> TicketsByPriority { get; init; } =
        Array.Empty<PriorityCountViewModel>();

    public IReadOnlyList<StatusCountViewModel> TicketsByStatus { get; init; } =
        Array.Empty<StatusCountViewModel>();

    public IReadOnlyList<TicketSummaryViewModel> RecentTickets { get; init; } =
        Array.Empty<TicketSummaryViewModel>();

    public IReadOnlyList<AdminActivityViewModel> RecentActivity { get; init; } =
        Array.Empty<AdminActivityViewModel>();

    public IReadOnlyList<TechnicianWorkloadViewModel> TechnicianWorkloads { get; init; } =
        Array.Empty<TechnicianWorkloadViewModel>();
}

public sealed class PriorityCountViewModel
{
    public string Priority { get; init; } = string.Empty;

    public int Count { get; init; }
}

public sealed class StatusCountViewModel
{
    public string Status { get; init; } = string.Empty;

    public int Count { get; init; }
}

public sealed class AdminActivityViewModel
{
    public int TicketId { get; init; }

    public string TicketReferenceNumber { get; init; } = string.Empty;

    public string ActorName { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Details { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}

public sealed class TechnicianWorkloadViewModel
{
    public string Name { get; init; } = string.Empty;

    public int AssignedTickets { get; init; }

    public int InProgressTickets { get; init; }

    public int ResolvedTickets { get; init; }
}

public sealed class UserManagementViewModel
{
    public IReadOnlyList<ManagedUserViewModel> Users { get; init; } =
        Array.Empty<ManagedUserViewModel>();
}

public sealed class ManagedUserViewModel
{
    public string UserId { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public string CurrentRole { get; init; } = string.Empty;
}

public sealed class SetUserActiveInput
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public bool? IsActive { get; set; }
}
