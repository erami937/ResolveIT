using System.Security.Claims;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.ViewModels.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Technician)]
public class TechnicianController(ApplicationDbContext dbContext) : Controller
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
            .Where(ticket => ticket.TechnicianId == userId);

        var model = new TechnicianDashboardViewModel
        {
            TotalAssignedTickets = await query.CountAsync(),
            OpenTickets = await query.CountAsync(
                ticket => ticket.Status == TicketStatus.Open),
            InProgressTickets = await query.CountAsync(
                ticket => ticket.Status == TicketStatus.InProgress),
            ResolvedTickets = await query.CountAsync(
                ticket => ticket.Status == TicketStatus.Resolved),
            RecentAssignments = await query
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
            RecentActivity = await dbContext.TicketHistories
                .AsNoTracking()
                .Where(history => history.Ticket.TechnicianId == userId)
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
