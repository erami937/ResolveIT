using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;
using Microsoft.AspNetCore.Http;
using HelpDesk.ViewModels.Notifications;

namespace HelpDesk.ViewModels.Tickets;

public sealed class TicketFilterInput
{
    [StringLength(100)]
    public string? Search { get; set; }

    public TicketStatus? Status { get; set; }

    public TicketPriority? Priority { get; set; }

    public int? CategoryId { get; set; }

    [StringLength(10)]
    public string Sort { get; set; } = "newest";

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;
}

public sealed class TicketListViewModel
{
    public string PageTitle { get; init; } = "Tickets";

    public IReadOnlyList<TicketListItemViewModel> Tickets { get; init; } =
        Array.Empty<TicketListItemViewModel>();

    public TicketFilterInput Filter { get; init; } = new();

    public IReadOnlyList<CategoryOptionViewModel> Categories { get; set; } =
        Array.Empty<CategoryOptionViewModel>();

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }

    public bool CanCreate { get; init; }
}

public sealed class TicketListItemViewModel
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public TicketPriority Priority { get; init; }

    public TicketStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public string EmployeeName { get; init; } = string.Empty;

    public string? TechnicianName { get; init; }

}

public sealed class CategoryOptionViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;
}

public sealed class CreateTicketInput
{
    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(4000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    public TicketPriority? Priority { get; set; }
}

public sealed class CreateTicketViewModel
{
    public CreateTicketInput Input { get; set; } = new();

    public IReadOnlyList<CategoryOptionViewModel> Categories { get; set; } =
        Array.Empty<CategoryOptionViewModel>();

    public IFormFileCollection Attachments { get; set; } =
        new FormFileCollection();
}

public sealed class CommentInput
{
    [Range(1, int.MaxValue)]
    public int TicketId { get; set; }

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;

    public IFormFileCollection Attachments { get; set; } =
        new FormFileCollection();
}

public sealed class StatusUpdateInput
{
    [Range(1, int.MaxValue)]
    public int TicketId { get; set; }

    [Required]
    public TicketStatus? Status { get; set; }
}

public sealed class AdminTicketUpdateInput
{
    [Range(1, int.MaxValue)]
    public int TicketId { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    public TicketPriority? Priority { get; set; }
}

public sealed class AssignTechnicianInput
{
    [Range(1, int.MaxValue)]
    public int TicketId { get; set; }

    [Required]
    public string TechnicianId { get; set; } = string.Empty;
}

public sealed class TicketDetailsViewModel
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public TicketPriority Priority { get; init; }

    public TicketStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public string EmployeeName { get; init; } = string.Empty;

    public string? TechnicianName { get; init; }

    public string? TechnicianId { get; init; }

    public IReadOnlyList<CommentItemViewModel> Comments { get; init; } =
        Array.Empty<CommentItemViewModel>();

    public IReadOnlyList<TicketHistoryItemViewModel> Histories { get; init; } =
        Array.Empty<TicketHistoryItemViewModel>();

    public IReadOnlyList<TicketAttachmentItemViewModel> Attachments { get; init; } =
        Array.Empty<TicketAttachmentItemViewModel>();

    public IReadOnlyList<CategoryOptionViewModel> Categories { get; init; } =
        Array.Empty<CategoryOptionViewModel>();

    public IReadOnlyList<TechnicianOptionViewModel> Technicians { get; init; } =
        Array.Empty<TechnicianOptionViewModel>();

    public bool CanComment { get; init; }

    public bool CanUpdateStatus { get; init; }

    public bool CanManageAdminDetails { get; init; }

    public bool CanAssignTechnician { get; init; }

    public bool CanRespondToSuggestions { get; init; }

    public IReadOnlyList<SimilarTicketSuggestionViewModel> Suggestions { get; init; } =
        Array.Empty<SimilarTicketSuggestionViewModel>();
}

public sealed class SimilarTicketSuggestionViewModel
{
    public int SourceTicketId { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public int Score { get; init; }

    public IReadOnlyList<SimilarSolutionLineViewModel> SolutionLines { get; init; } =
        Array.Empty<SimilarSolutionLineViewModel>();
}

public sealed class SimilarSolutionLineViewModel
{
    public string RoleLabel { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}

public sealed class SuggestionDecisionInput
{
    [Range(1, int.MaxValue)]
    public int TicketId { get; set; }

    public int SourceTicketId { get; set; }
}

public sealed class CommentItemViewModel
{
    public string AuthorName { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public bool IsCurrentUser { get; init; }

    public IReadOnlyList<TicketAttachmentItemViewModel> Attachments { get; init; } =
        Array.Empty<TicketAttachmentItemViewModel>();
}

public sealed class TicketAttachmentItemViewModel
{
    public int Id { get; init; }

    public string OriginalFileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public long FileSize { get; init; }

    public DateTime UploadedAt { get; init; }
}

public sealed class TicketHistoryItemViewModel
{
    public string ActorName { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Details { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}

public sealed class TechnicianOptionViewModel
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;
}

public sealed class TicketSummaryViewModel
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public TicketStatus Status { get; init; }

    public TicketPriority Priority { get; init; }

    public DateTime CreatedAt { get; init; }
}

public sealed class EmployeeDashboardViewModel
{
    public int TotalTickets { get; init; }

    public int OpenTickets { get; init; }

    public int InProgressTickets { get; init; }

    public int ResolvedTickets { get; init; }

    public IReadOnlyList<TicketSummaryViewModel> RecentTickets { get; init; } =
        Array.Empty<TicketSummaryViewModel>();

    public IReadOnlyList<NotificationItemViewModel> RecentNotifications { get; init; } =
        Array.Empty<NotificationItemViewModel>();

    public IReadOnlyList<TicketActivityViewModel> RecentActivity { get; init; } =
        Array.Empty<TicketActivityViewModel>();
}

public sealed class TechnicianDashboardViewModel
{
    public int TotalAssignedTickets { get; init; }

    public int OpenTickets { get; init; }

    public int InProgressTickets { get; init; }

    public int ResolvedTickets { get; init; }

    public IReadOnlyList<TicketSummaryViewModel> RecentAssignments { get; init; } =
        Array.Empty<TicketSummaryViewModel>();

    public IReadOnlyList<TicketActivityViewModel> RecentActivity { get; init; } =
        Array.Empty<TicketActivityViewModel>();
}

public sealed class TicketActivityViewModel
{
    public int TicketId { get; init; }

    public string TicketReferenceNumber { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Details { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}
