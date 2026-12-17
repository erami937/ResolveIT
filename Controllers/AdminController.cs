using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.ViewModels.Admin;
using HelpDesk.ViewModels.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await userManager.Users
            .AsNoTracking()
            .ToListAsync();
        var totalEmployees = 0;
        var totalTechnicians = 0;
        var technicianWorkloads = new List<TechnicianWorkloadViewModel>();

        foreach (var user in users)
        {
            if (await userManager.IsInRoleAsync(user, RoleNames.Employee))
            {
                totalEmployees++;
            }

            if (await userManager.IsInRoleAsync(user, RoleNames.Technician))
            {
                totalTechnicians++;
                technicianWorkloads.Add(new TechnicianWorkloadViewModel
                {
                    Name = $"{user.FirstName} {user.LastName}".Trim(),
                    AssignedTickets = await dbContext.Tickets.CountAsync(
                        ticket => ticket.TechnicianId == user.Id),
                    InProgressTickets = await dbContext.Tickets.CountAsync(
                        ticket =>
                            ticket.TechnicianId == user.Id &&
                            ticket.Status == TicketStatus.InProgress),
                    ResolvedTickets = await dbContext.Tickets.CountAsync(
                        ticket =>
                            ticket.TechnicianId == user.Id &&
                            ticket.Status == TicketStatus.Resolved)
                });
            }
        }

        var priorityCounts = await dbContext.Tickets
            .GroupBy(ticket => ticket.Priority)
            .Select(group => new
            {
                Priority = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(item => item.Priority, item => item.Count);

        var statusCounts = await dbContext.Tickets
            .GroupBy(ticket => ticket.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(item => item.Status, item => item.Count);

        var totalUsers = users.Count;
        var activeUsers = users.Count(user => user.IsActive);

        var model = new AdminDashboardViewModel
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            InactiveUsers = totalUsers - activeUsers,
            TotalEmployees = totalEmployees,
            TotalTechnicians = totalTechnicians,
            TotalTickets = await dbContext.Tickets.CountAsync(),
            OpenTickets = await dbContext.Tickets.CountAsync(
                ticket => ticket.Status == TicketStatus.Open),
            InProgressTickets = await dbContext.Tickets.CountAsync(
                ticket => ticket.Status == TicketStatus.InProgress),
            ResolvedTickets = await dbContext.Tickets.CountAsync(
                ticket => ticket.Status == TicketStatus.Resolved),
            UnassignedTickets = await dbContext.Tickets.CountAsync(
                ticket => ticket.TechnicianId == null),
            TicketsByPriority = Enum.GetValues<TicketPriority>()
                .Select(priority => new PriorityCountViewModel
                {
                    Priority = priority.ToString(),
                    Count = priorityCounts.GetValueOrDefault(priority)
                })
                .ToList(),
            TicketsByStatus = Enum.GetValues<TicketStatus>()
                .Select(status => new StatusCountViewModel
                {
                    Status = status.ToString(),
                    Count = statusCounts.GetValueOrDefault(status)
                })
                .ToList(),
            RecentTickets = await dbContext.Tickets
                .AsNoTracking()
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
                .OrderByDescending(history => history.CreatedAt)
                .Take(5)
                .Select(history => new AdminActivityViewModel
                {
                    TicketId = history.TicketId,
                    TicketReferenceNumber = history.Ticket.ReferenceNumber,
                    ActorName = $"{history.User.FirstName} {history.User.LastName}",
                    Action = history.Action,
                    Details = history.Details,
                    CreatedAt = history.CreatedAt
                })
                .ToListAsync(),
            TechnicianWorkloads = technicianWorkloads
                .OrderByDescending(workload => workload.AssignedTickets)
                .ToList()
        };

        return View(model);
    }
}
