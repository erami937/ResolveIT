using System.Security.Claims;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.ViewModels.Tickets;
using HelpDesk.ViewModels.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Employee)]
public class EmployeeController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Forbid();
        }

        var query = dbContext.Tickets
            .AsNoTracking()
            .Where(ticket => ticket.EmployeeId == userId);

        var model = new EmployeeDashboardViewModel
        {
            TotalTickets = await query.CountAsync(),
            OpenTickets = await query.CountAsync(
                ticket => ticket.Status == TicketStatus.Open),
            InProgressTickets = await query.CountAsync(
                ticket => ticket.Status == TicketStatus.InProgress),
            ResolvedTickets = await query.CountAsync(
                ticket => ticket.Status == TicketStatus.Resolved),
            RecentTickets = await query
                .OrderByDescending(ticket => ticket.CreatedAt)
                .Take(5)
                .Select(ticket => new TicketSummaryViewModel
                {
                    Id = ticket.Id,
                    ReferenceNumber = ticket.ReferenceNumber,
                    Title = ticket.Title,
                    Status = ticket.Status,
                    Priority = ticket.Priority,
                    CreatedAt = ticket.CreatedAt
                })
                .ToListAsync(),
            RecentNotifications = await dbContext.Notifications
                .AsNoTracking()
                .Where(notification => notification.UserId == userId)
                .OrderByDescending(notification => notification.CreatedAt)
                .Take(5)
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
                .ToListAsync(),
            RecentActivity = await dbContext.TicketHistories
                .AsNoTracking()
                .Where(history => history.Ticket.EmployeeId == userId)
                .OrderByDescending(history => history.CreatedAt)
                .Take(5)
                .Select(history => new TicketActivityViewModel
                {
                    TicketId = history.TicketId,
                    TicketReferenceNumber = history.Ticket.ReferenceNumber,
                    Action = history.Action,
                    Details = history.Details,
                    CreatedAt = history.CreatedAt
                })
                .ToListAsync()
        };

        return View(model);
    }
}
