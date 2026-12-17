using System.Security.Claims;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.Services;
using HelpDesk.ViewModels.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize]
public class TicketController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TicketAuthorizationService ticketAuthorization,
    NotificationService notificationService,
    AttachmentValidator attachmentValidator,
    AttachmentStorageService attachmentStorage) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    [Authorize(Roles = RoleNames.AllRoles)]
    public async Task<IActionResult> Index(TicketFilterInput filter)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        IQueryable<Ticket> query = dbContext.Tickets.AsNoTracking();

        if (User.IsInRole(RoleNames.Employee))
        {
            query = query.Where(ticket => ticket.EmployeeId == userId);
        }
        else if (User.IsInRole(RoleNames.Technician))
        {
            query = query.Where(ticket => ticket.TechnicianId == userId);
        }
        else if (!User.IsInRole(RoleNames.Admin))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var search = filter.Search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(ticket =>
                ticket.Title.Contains(search) ||
                ticket.ReferenceNumber.Contains(search));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(ticket => ticket.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(ticket => ticket.Priority == filter.Priority.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(ticket => ticket.CategoryId == filter.CategoryId.Value);
        }

        query = filter.Sort == "oldest"
            ? query.OrderBy(ticket => ticket.CreatedAt)
            : query.OrderByDescending(ticket => ticket.CreatedAt);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        var page = Math.Min(Math.Max(filter.Page, 1), totalPages);

        var tickets = await query
            .Include(ticket => ticket.Category)
            .Include(ticket => ticket.Employee)
            .Include(ticket => ticket.Technician)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(ticket => new TicketListItemViewModel
            {
                Id = ticket.Id,
                ReferenceNumber = ticket.ReferenceNumber,
                Title = ticket.Title,
                CategoryName = ticket.Category.Name,
                Priority = ticket.Priority,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                EmployeeName = $"{ticket.Employee.FirstName} {ticket.Employee.LastName}",
                TechnicianName = ticket.Technician == null
                    ? null
                    : $"{ticket.Technician.FirstName} {ticket.Technician.LastName}"
            })
            .ToListAsync();

        var categories = await GetCategoryOptionsAsync();
        var pageTitle = User.IsInRole(RoleNames.Admin)
            ? "All tickets"
            : User.IsInRole(RoleNames.Technician)
                ? "Assigned tickets"
                : "My tickets";

        return View(new TicketListViewModel
        {
            PageTitle = pageTitle,
            Tickets = tickets,
            Filter = filter,
            Categories = categories,
            Page = page,
            PageSize = PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            CanCreate = User.IsInRole(RoleNames.Employee)
        });
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Employee)]
    public async Task<IActionResult> Create()
    {
        return View(new CreateTicketViewModel
        {
            Categories = await GetCategoryOptionsAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Employee)]
    public async Task<IActionResult> Create(
        CreateTicketViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoryOptionsAsync();
            return View(model);
        }

        var input = model.Input;

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!input.Priority.HasValue ||
            !Enum.IsDefined(input.Priority.Value))
        {
            ModelState.AddModelError(nameof(input.Priority), "Select a valid priority.");
            model.Categories = await GetCategoryOptionsAsync();
            return View(model);
        }

        var categoryExists = await dbContext.Categories.AnyAsync(category =>
            category.Id == input.CategoryId && category.IsActive,
            cancellationToken);
        if (!categoryExists)
        {
            ModelState.AddModelError(nameof(input.CategoryId), "Select a valid category.");
            model.Categories = await GetCategoryOptionsAsync();
            return View(model);
        }

        IReadOnlyList<AttachmentValidationResult> validations;
        try
        {
            validations = await attachmentValidator.ValidateAsync(
                model.Attachments,
                cancellationToken);
        }
        catch (AttachmentValidationException exception)
        {
            ModelState.AddModelError(
                nameof(model.Attachments),
                exception.Message);
            model.Categories = await GetCategoryOptionsAsync();
            return View(model);
        }

        var referenceSuffix = Guid.NewGuid().ToString("N")[..8];
        var ticket = new Ticket
        {
            ReferenceNumber =
                $"HD-{DateTime.UtcNow:yyyyMMdd}-{referenceSuffix}".ToUpperInvariant(),
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            CategoryId = input.CategoryId,
            Priority = input.Priority.Value,
            Status = TicketStatus.Open,
            EmployeeId = userId
        };

        ticket.Histories.Add(new TicketHistory
        {
            UserId = userId,
            Action = "TicketCreated",
            Details = "Ticket created."
        });

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            dbContext.Tickets.Add(ticket);
            await dbContext.SaveChangesAsync(cancellationToken);

            await StoreAttachmentsAsync(
                model.Attachments,
                validations,
                ticket.Id,
                commentId: null,
                userId,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (AttachmentStorageException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(
                nameof(model.Attachments),
                exception.Message);
            model.Categories = await GetCategoryOptionsAsync();
            return View(model);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(
                string.Empty,
                "The ticket could not be created.");
            model.Categories = await GetCategoryOptionsAsync();
            return View(model);
        }

        TempData["Success"] = $"Ticket {ticket.ReferenceNumber} was created.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.AllRoles)]
    public async Task<IActionResult> Details(int id)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .Include(ticket => ticket.Category)
            .Include(ticket => ticket.Employee)
            .Include(ticket => ticket.Technician)
            .Include(ticket => ticket.Comments)
                .ThenInclude(comment => comment.User)
            .Include(ticket => ticket.Comments)
                .ThenInclude(comment => comment.Attachments)
            .Include(ticket => ticket.Attachments)
            .Include(ticket => ticket.Histories)
                .ThenInclude(history => history.User)
            .SingleOrDefaultAsync(ticket => ticket.Id == id);

        if (ticket is null)
        {
            return NotFound();
        }

        if (!ticketAuthorization.CanAccess(User, ticket, TicketAccessAction.View))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var categories = User.IsInRole(RoleNames.Admin)
            ? await GetCategoryOptionsAsync()
            : Array.Empty<CategoryOptionViewModel>();
        var technicians = User.IsInRole(RoleNames.Admin)
            ? await GetActiveTechniciansAsync()
            : Array.Empty<TechnicianOptionViewModel>();
        var suggestionState = await BuildSuggestionStateAsync(ticket);

        return View(new TicketDetailsViewModel
        {
            Id = ticket.Id,
            ReferenceNumber = ticket.ReferenceNumber,
            Title = ticket.Title,
            Description = ticket.Description,
            CategoryName = ticket.Category.Name,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            Status = ticket.Status,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            EmployeeName = $"{ticket.Employee.FirstName} {ticket.Employee.LastName}",
            TechnicianName = ticket.Technician is null
                ? null
                : $"{ticket.Technician.FirstName} {ticket.Technician.LastName}",
            TechnicianId = ticket.TechnicianId,
            Comments = ticket.Comments
                .OrderBy(comment => comment.CreatedAt)
                .Select(comment => new CommentItemViewModel
                {
                    AuthorName = $"{comment.User.FirstName} {comment.User.LastName}",
                    Content = comment.Content,
                    CreatedAt = comment.CreatedAt,
                    IsCurrentUser = comment.UserId == GetCurrentUserId(),
                    Attachments = comment.Attachments
                        .OrderBy(attachment => attachment.UploadedAt)
                        .Select(attachment => new TicketAttachmentItemViewModel
                        {
                            Id = attachment.Id,
                            OriginalFileName = attachment.OriginalFileName,
                            ContentType = attachment.ContentType,
                            FileSize = attachment.FileSize,
                            UploadedAt = attachment.UploadedAt
                        })
                        .ToList()
                })
                .ToList(),
            Histories = ticket.Histories
                .OrderByDescending(history => history.CreatedAt)
                .Select(history => new TicketHistoryItemViewModel
                {
                    ActorName = $"{history.User.FirstName} {history.User.LastName}",
                    Action = history.Action,
                    Details = history.Details,
                    CreatedAt = history.CreatedAt
                })
                .ToList(),
            Attachments = ticket.Attachments
                .OrderBy(attachment => attachment.UploadedAt)
                .Select(attachment => new TicketAttachmentItemViewModel
                {
                    Id = attachment.Id,
                    OriginalFileName = attachment.OriginalFileName,
                    ContentType = attachment.ContentType,
                    FileSize = attachment.FileSize,
                    UploadedAt = attachment.UploadedAt
                })
                .ToList(),
            Categories = categories,
            Technicians = technicians,
            CanComment = ticketAuthorization.CanAccess(
                User,
                ticket,
                TicketAccessAction.Comment),
            CanUpdateStatus = ticketAuthorization.CanAccess(
                User,
                ticket,
                TicketAccessAction.UpdateStatus),
            CanManageAdminDetails = User.IsInRole(RoleNames.Admin),
            CanAssignTechnician = User.IsInRole(RoleNames.Admin),
            CanRespondToSuggestions = suggestionState.CanRespond,
            Suggestions = suggestionState.Suggestions
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Employee)]
    public Task<IActionResult> AcceptSuggestion(SuggestionDecisionInput input)
    {
        return DecideSuggestionAsync(input, accepted: true);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Employee)]
    public Task<IActionResult> DeclineSuggestion(SuggestionDecisionInput input)
    {
        return DecideSuggestionAsync(input, accepted: false);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.AllRoles)]
    public async Task<IActionResult> AddComment(
        CommentInput input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Comment content is invalid.";
            return RedirectToAction(nameof(Details), new { id = input.TicketId });
        }

        var ticket = await dbContext.Tickets
            .SingleOrDefaultAsync(
                ticket => ticket.Id == input.TicketId,
                cancellationToken);
        if (ticket is null)
        {
            return NotFound();
        }

        if (!ticketAuthorization.CanAccess(User, ticket, TicketAccessAction.Comment))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        IReadOnlyList<AttachmentValidationResult> validations;
        try
        {
            validations = await attachmentValidator.ValidateAsync(
                input.Attachments,
                cancellationToken);
        }
        catch (AttachmentValidationException exception)
        {
            TempData["Error"] = exception.Message;
            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }

        var comment = new Comment
        {
            TicketId = ticket.Id,
            UserId = userId,
            Content = input.Content.Trim()
        };
        dbContext.Comments.Add(comment);
        dbContext.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            Action = "CommentAdded",
            Details = "A comment was added."
        });

        ticket.UpdatedAt = DateTime.UtcNow;

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await StoreAttachmentsAsync(
                input.Attachments,
                validations,
                ticket.Id,
                comment.Id,
                userId,
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (AttachmentStorageException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["Error"] = exception.Message;
            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["Error"] = "The comment could not be added.";
            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }

        var actorRole = User.IsInRole(RoleNames.Technician)
            ? RoleNames.Technician
            : User.IsInRole(RoleNames.Admin)
                ? RoleNames.Admin
                : RoleNames.Employee;
        await notificationService.NotifyCommentAddedAsync(
            ticket,
            userId,
            actorRole,
            comment.Id);

        TempData["Success"] = "Comment added.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Technician")]
    public async Task<IActionResult> UpdateStatus(StatusUpdateInput input)
    {
        if (!ModelState.IsValid ||
            !input.Status.HasValue ||
            !Enum.IsDefined(input.Status.Value))
        {
            return BadRequest();
        }

        var ticket = await dbContext.Tickets
            .SingleOrDefaultAsync(ticket => ticket.Id == input.TicketId);
        if (ticket is null)
        {
            return NotFound();
        }

        if (!ticketAuthorization.CanAccess(
            User,
            ticket,
            TicketAccessAction.UpdateStatus))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var isAdmin = User.IsInRole(RoleNames.Admin);
        if (!isAdmin &&
            input.Status != TicketStatus.InProgress &&
            input.Status != TicketStatus.Resolved)
        {
            return BadRequest("Technicians can only set In Progress or Resolved.");
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var previousStatus = ticket.Status;
        ticket.Status = input.Status.Value;
        ticket.UpdatedAt = DateTime.UtcNow;
        ticket.ClosedAt = input.Status == TicketStatus.Closed
            ? DateTime.UtcNow
            : null;

        dbContext.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            Action = "StatusChanged",
            Details = $"{previousStatus} -> {ticket.Status}"
        });

        await dbContext.SaveChangesAsync();

        if (User.IsInRole(RoleNames.Technician))
        {
            await notificationService.NotifyStatusChangedAsync(ticket, userId);
        }

        TempData["Success"] = "Ticket status updated.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> UpdateDetails(AdminTicketUpdateInput input)
    {
        if (!ModelState.IsValid ||
            !input.Priority.HasValue ||
            !Enum.IsDefined(input.Priority.Value))
        {
            return BadRequest();
        }

        var ticket = await dbContext.Tickets
            .Include(ticket => ticket.Category)
            .SingleOrDefaultAsync(ticket => ticket.Id == input.TicketId);
        if (ticket is null)
        {
            return NotFound();
        }

        if (!ticketAuthorization.CanAccess(User, ticket, TicketAccessAction.View))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var category = await dbContext.Categories
            .SingleOrDefaultAsync(category =>
                category.Id == input.CategoryId && category.IsActive);
        if (category is null)
        {
            return BadRequest("Select a valid active category.");
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var previousCategory = ticket.Category.Name;
        var previousPriority = ticket.Priority;
        ticket.CategoryId = category.Id;
        ticket.Priority = input.Priority.Value;
        ticket.UpdatedAt = DateTime.UtcNow;

        dbContext.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            Action = "TicketUpdated",
            Details =
                $"Category: {previousCategory} -> {category.Name}; " +
                $"Priority: {previousPriority} -> {ticket.Priority}"
        });

        await dbContext.SaveChangesAsync();

        await notificationService.NotifyTicketDetailsChangedAsync(ticket, userId);

        TempData["Success"] = "Ticket details updated.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Assign(AssignTechnicianInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var ticket = await dbContext.Tickets
            .Include(ticket => ticket.Technician)
            .SingleOrDefaultAsync(ticket => ticket.Id == input.TicketId);
        if (ticket is null)
        {
            return NotFound();
        }

        if (!ticketAuthorization.CanAccess(User, ticket, TicketAccessAction.View))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var technician = await userManager.FindByIdAsync(input.TechnicianId);
        if (technician is null ||
            !technician.IsActive ||
            !await userManager.IsInRoleAsync(technician, RoleNames.Technician))
        {
            return BadRequest("Select an active Technician account.");
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        ticket.TechnicianId = technician.Id;
        ticket.UpdatedAt = DateTime.UtcNow;

        dbContext.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            Action = "TechnicianAssigned",
            Details = $"Assigned to {technician.Email}."
        });

        await dbContext.SaveChangesAsync();

        await notificationService.NotifyTicketAssignedAsync(ticket, userId);

        TempData["Success"] = $"Ticket assigned to {technician.Email}.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    private async Task<IActionResult> DecideSuggestionAsync(
        SuggestionDecisionInput input,
        bool accepted)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var ticket = await dbContext.Tickets
            .Include(item => item.Histories)
            .SingleOrDefaultAsync(item => item.Id == input.TicketId);
        if (ticket is null)
        {
            return NotFound();
        }

        if (!User.IsInRole(RoleNames.Employee) ||
            !string.Equals(ticket.EmployeeId, userId, StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (ticket.Status != TicketStatus.Open || HasSuggestionDecision(ticket))
        {
            TempData["Error"] = "This suggestion is no longer available.";
            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }

        string details;
        if (accepted)
        {
            var matches = await FindSimilarTicketsAsync(ticket);
            var match = matches.SingleOrDefault(item =>
                item.TicketId == input.SourceTicketId);
            if (input.SourceTicketId <= 0 || match is null)
            {
                return BadRequest("Select a suggested resolved ticket.");
            }

            details =
                $"Suggested solution from {match.ReferenceNumber} was recorded. " +
                "The ticket stays open until a technician confirms it.";
        }
        else
        {
            details = "The employee continued with a technician. No previous solution was applied.";
        }

        ticket.UpdatedAt = DateTime.UtcNow;
        dbContext.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            Action = accepted
                ? SuggestionActions.Accepted
                : SuggestionActions.Declined,
            Details = details
        });
        await dbContext.SaveChangesAsync();

        TempData["Success"] = accepted
            ? "The suggestion was saved. This ticket is still open."
            : "The ticket will continue with a technician.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    private async Task<(
        bool CanRespond,
        IReadOnlyList<SimilarTicketSuggestionViewModel> Suggestions)>
        BuildSuggestionStateAsync(Ticket ticket)
    {
        var userId = GetCurrentUserId();
        var isOwner = User.IsInRole(RoleNames.Employee) &&
            string.Equals(ticket.EmployeeId, userId, StringComparison.Ordinal);
        var isAssignedTechnician =
            User.IsInRole(RoleNames.Technician) &&
            string.Equals(ticket.TechnicianId, userId, StringComparison.Ordinal);

        var canRespond = isOwner &&
            ticket.Status == TicketStatus.Open &&
            !HasSuggestionDecision(ticket);

        if (!isAssignedTechnician &&
            (!isOwner || !canRespond))
        {
            return (false, Array.Empty<SimilarTicketSuggestionViewModel>());
        }

        var matches = await FindSimilarTicketsAsync(ticket);
        var suggestions = matches
            .Select(match => new SimilarTicketSuggestionViewModel
            {
                SourceTicketId = match.TicketId,
                ReferenceNumber = match.ReferenceNumber,
                Title = match.Title,
                Score = match.Score,
                SolutionLines = match.SolutionLines
                    .Select(line => new SimilarSolutionLineViewModel
                    {
                        RoleLabel = line.RoleLabel,
                        Content = line.Content,
                        CreatedAt = line.CreatedAt
                    })
                    .ToList()
            })
            .ToList();

        return (canRespond && suggestions.Count > 0, suggestions);
    }

    private async Task<IReadOnlyList<SimilarTicketMatch>> FindSimilarTicketsAsync(
        Ticket ticket)
    {
        var candidates = await dbContext.Tickets
            .AsNoTracking()
            .Include(candidate => candidate.Comments)
            .Where(candidate => candidate.Id != ticket.Id)
            .Where(candidate => candidate.CategoryId == ticket.CategoryId)
            .Where(candidate =>
                candidate.Status == TicketStatus.Resolved ||
                candidate.Status == TicketStatus.Closed)
            .ToListAsync();

        var technicians = await userManager.GetUsersInRoleAsync(RoleNames.Technician);
        var technicianUserIds = technicians
            .Select(technician => technician.Id)
            .ToHashSet(StringComparer.Ordinal);

        return SimilarTicketSearch.Find(
            candidates,
            ticket.Title,
            ticket.Description,
            technicianUserIds);
    }

    private static bool HasSuggestionDecision(Ticket ticket)
    {
        return ticket.Histories.Any(history =>
            history.Action == SuggestionActions.Accepted ||
            history.Action == SuggestionActions.Declined);
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task StoreAttachmentsAsync(
        IFormFileCollection files,
        IReadOnlyList<AttachmentValidationResult> validations,
        int ticketId,
        int? commentId,
        string userId,
        CancellationToken cancellationToken)
    {
        var storedFiles = new List<StoredAttachment>();

        try
        {
            for (var index = 0; index < files.Count; index++)
            {
                var stored = await attachmentStorage.SaveAsync(
                    files[index],
                    validations[index],
                    cancellationToken);
                storedFiles.Add(stored);

                dbContext.TicketAttachments.Add(new TicketAttachment
                {
                    TicketId = ticketId,
                    CommentId = commentId,
                    UploadedByUserId = userId,
                    OriginalFileName = validations[index].SafeFileName,
                    StoredFileName = stored.StoredFileName,
                    ContentType = validations[index].ContentType,
                    FileSize = validations[index].FileSize
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (AttachmentStorageException)
        {
            await DeleteStoredFilesAsync(storedFiles, cancellationToken);
            throw;
        }
        catch (DbUpdateException)
        {
            await DeleteStoredFilesAsync(storedFiles, cancellationToken);
            throw;
        }
    }

    private async Task DeleteStoredFilesAsync(
        IReadOnlyList<StoredAttachment> storedFiles,
        CancellationToken cancellationToken)
    {
        foreach (var storedFile in storedFiles)
        {
            await attachmentStorage.DeleteAsync(
                storedFile.StoredFileName,
                cancellationToken);
        }
    }

    private async Task<IReadOnlyList<CategoryOptionViewModel>>
        GetCategoryOptionsAsync()
    {
        return await dbContext.Categories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryOptionViewModel
            {
                Id = category.Id,
                Name = category.Name
            })
            .ToListAsync();
    }

    private async Task<IReadOnlyList<TechnicianOptionViewModel>>
        GetActiveTechniciansAsync()
    {
        var activeUsers = await userManager.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .OrderBy(user => user.Email)
            .ToListAsync();

        var technicians = new List<TechnicianOptionViewModel>();
        foreach (var user in activeUsers)
        {
            if (await userManager.IsInRoleAsync(user, RoleNames.Technician))
            {
                technicians.Add(new TechnicianOptionViewModel
                {
                    Id = user.Id,
                    Name = $"{user.FirstName} {user.LastName} ({user.Email})".Trim()
                });
            }
        }

        return technicians;
    }
}
