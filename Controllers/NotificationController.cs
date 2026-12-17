using System.Security.Claims;
using HelpDesk.Data;
using HelpDesk.ViewModels.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize]
public class NotificationController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var query = dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Min(Math.Max(page, 1), totalPages);

        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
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
            .ToListAsync();

        var unreadCount = await dbContext.Notifications.CountAsync(
            notification =>
                notification.UserId == userId &&
                !notification.IsRead);

        return View(new NotificationCenterViewModel
        {
            Notifications = notifications,
            Page = page,
            TotalPages = totalPages,
            UnreadCount = unreadCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(MarkNotificationReadInput input)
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

        var notification = await dbContext.Notifications
            .SingleOrDefaultAsync(notification =>
                notification.Id == input.Id &&
                notification.UserId == userId);

        if (notification is null)
        {
            return NotFound();
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var now = DateTime.UtcNow;
        var notifications = await dbContext.Notifications
            .Where(notification =>
                notification.UserId == userId &&
                !notification.IsRead)
            .ToListAsync();

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
            notification.ReadAt = now;
        }

        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
