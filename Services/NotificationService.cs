using System.Security.Claims;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.ViewModels.Notifications;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public sealed class NotificationService(ApplicationDbContext dbContext)
{
    public async Task<IReadOnlyList<NotificationItemViewModel>>
        GetRecentNotificationsAsync(
            ClaimsPrincipal principal,
            int count = 5,
            CancellationToken cancellationToken = default)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<NotificationItemViewModel>();
        }

        count = Math.Clamp(count, 1, 20);

        return await dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt)
            .Take(count)
            .Select(notification => new NotificationItemViewModel
            {
                Id = notification.Id,
                TicketId = notification.TicketId,
                TicketReferenceNumber = notification.Ticket.ReferenceNumber,
                Title = notification.Title,
                Message = notification.Message,
                Type = notification.Type,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return 0;
        }

        return await dbContext.Notifications.CountAsync(
            notification =>
                notification.UserId == userId &&
                !notification.IsRead,
            cancellationToken);
    }

    public async Task NotifyTicketAssignedAsync(
        Ticket ticket,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ticket.TechnicianId) ||
            ticket.TechnicianId == actorUserId)
        {
            return;
        }

        await CreateAsync(
            ticket.TechnicianId,
            ticket,
            "Assignment",
            $"assignment:{ticket.Id}:{ticket.TechnicianId}:{actorUserId}",
            "Ticket assigned",
            $"Ticket {ticket.ReferenceNumber} was assigned to you.",
            cancellationToken);
    }

    public async Task NotifyStatusChangedAsync(
        Ticket ticket,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (ticket.EmployeeId == actorUserId)
        {
            return;
        }

        await CreateAsync(
            ticket.EmployeeId,
            ticket,
            "Status",
            $"status:{ticket.Id}:{ticket.Status}:{actorUserId}",
            "Ticket status updated",
            $"Ticket {ticket.ReferenceNumber} is now {ticket.Status}.",
            cancellationToken);
    }

    public async Task NotifyCommentAddedAsync(
        Ticket ticket,
        string actorUserId,
        string actorRole,
        int commentId,
        CancellationToken cancellationToken = default)
    {
        string? recipientUserId = actorRole switch
        {
            RoleNames.Technician => ticket.EmployeeId,
            RoleNames.Employee => ticket.TechnicianId,
            _ => null
        };

        if (string.IsNullOrWhiteSpace(recipientUserId) ||
            recipientUserId == actorUserId)
        {
            return;
        }

        await CreateAsync(
            recipientUserId,
            ticket,
            "Comment",
            $"comment:{commentId}",
            "New ticket comment",
            $"A new comment was added to ticket {ticket.ReferenceNumber}.",
            cancellationToken);
    }

    public async Task NotifyTicketDetailsChangedAsync(
        Ticket ticket,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (ticket.EmployeeId == actorUserId)
        {
            return;
        }

        await CreateAsync(
            ticket.EmployeeId,
            ticket,
            "TicketUpdate",
            $"details:{ticket.Id}:{ticket.CategoryId}:{ticket.Priority}:{actorUserId}",
            "Ticket details updated",
            $"Priority or category changed for ticket {ticket.ReferenceNumber}.",
            cancellationToken);
    }

    private async Task CreateAsync(
        string userId,
        Ticket ticket,
        string type,
        string eventKey,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Notifications.AnyAsync(
            notification =>
                notification.UserId == userId &&
                notification.EventKey == eventKey,
            cancellationToken);

        if (exists)
        {
            return;
        }

        dbContext.Notifications.Add(new Notification
        {
            UserId = userId,
            TicketId = ticket.Id,
            Title = title,
            Message = message,
            Type = type,
            EventKey = eventKey,
            IsRead = false
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
