using System.Security.Claims;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.ViewModels.Profile;
using HelpDesk.ViewModels.Shared;
using HelpDesk.Services;
using HelpDesk.ViewModels.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize]
public class ProfileController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    NotificationService notificationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault(
            roleName => RoleNames.All.Contains(roleName)) ??
            "No role";

        var statistics = await BuildStatisticsAsync(userId, role);
        var recentActivity = await dbContext.TicketHistories
            .AsNoTracking()
            .Where(history => history.UserId == userId)
            .OrderByDescending(history => history.CreatedAt)
            .Take(5)
            .Select(history => new ProfileActivityViewModel
            {
                TicketId = history.TicketId,
                TicketReferenceNumber = history.Ticket.ReferenceNumber,
                Action = history.Action,
                Details = history.Details,
                CreatedAt = history.CreatedAt
            })
            .ToListAsync();
        var recentNotifications =
            await notificationService.GetRecentNotificationsAsync(User, 5);

        return View(new ProfileViewModel
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email ?? string.Empty,
            Role = role,
            IsActive = user.IsActive,
            Statistics = statistics,
            RecentActivity = recentActivity,
            RecentNotifications = recentNotifications
        });
    }

    private async Task<IReadOnlyList<StatCardViewModel>> BuildStatisticsAsync(
        string userId,
        string role)
    {
        if (role == RoleNames.Admin)
        {
            var activeUsers = await userManager.Users
                .AsNoTracking()
                .Where(user => user.IsActive)
                .ToListAsync();
            var activeTechnicians = 0;

            foreach (var activeUser in activeUsers)
            {
                if (await userManager.IsInRoleAsync(
                    activeUser,
                    RoleNames.Technician))
                {
                    activeTechnicians++;
                }
            }

            return
            [
                new StatCardViewModel
                {
                    Title = "Users",
                    Value = await userManager.Users.CountAsync(),
                    Icon = "users",
                    Color = "blue"
                },
                new StatCardViewModel
                {
                    Title = "Tickets",
                    Value = await dbContext.Tickets.CountAsync(),
                    Icon = "ticket",
                    Color = "warning"
                },
                new StatCardViewModel
                {
                    Title = "Active technicians",
                    Value = activeTechnicians,
                    Icon = "check",
                    Color = "success"
                }
            ];
        }

        if (role == RoleNames.Technician)
        {
            var assigned = dbContext.Tickets
                .AsNoTracking()
                .Where(ticket => ticket.TechnicianId == userId);

            return
            [
                new StatCardViewModel
                {
                    Title = "Assigned",
                    Value = await assigned.CountAsync(),
                    Icon = "ticket",
                    Color = "blue"
                },
                new StatCardViewModel
                {
                    Title = "In progress",
                    Value = await assigned.CountAsync(
                        ticket => ticket.Status == TicketStatus.InProgress),
                    Icon = "clock",
                    Color = "warning"
                },
                new StatCardViewModel
                {
                    Title = "Resolved",
                    Value = await assigned.CountAsync(
                        ticket => ticket.Status == TicketStatus.Resolved),
                    Icon = "check",
                    Color = "success"
                }
            ];
        }

        var owned = dbContext.Tickets
            .AsNoTracking()
            .Where(ticket => ticket.EmployeeId == userId);

        return
        [
            new StatCardViewModel
            {
                Title = "My tickets",
                Value = await owned.CountAsync(),
                Icon = "ticket",
                Color = "blue"
            },
            new StatCardViewModel
            {
                Title = "Open",
                Value = await owned.CountAsync(
                    ticket => ticket.Status == TicketStatus.Open),
                Icon = "clock",
                Color = "warning"
            },
            new StatCardViewModel
            {
                Title = "Resolved",
                Value = await owned.CountAsync(
                    ticket => ticket.Status == TicketStatus.Resolved),
                Icon = "check",
                Color = "success"
            }
        ];
    }
}
