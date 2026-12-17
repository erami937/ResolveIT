using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class UserManagementController(
    UserManager<ApplicationUser> userManager,
    ILogger<UserManagementController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .ToListAsync();

        var managedUsers = new List<ManagedUserViewModel>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            managedUsers.Add(new ManagedUserViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                IsActive = user.IsActive,
                CurrentRole = roles.Count == 0
                    ? "Unassigned"
                    : string.Join(", ", roles)
            });
        }

        return View(new UserManagementViewModel { Users = managedUsers });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(SetUserActiveInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.Equals(input.UserId, currentUserId, StringComparison.Ordinal) &&
            input.IsActive == false)
        {
            return Forbid();
        }

        var user = await userManager.FindByIdAsync(input.UserId);
        if (user is null)
        {
            return NotFound();
        }

        user.IsActive = input.IsActive!.Value;
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            TempData["Error"] = string.Join(
                " ",
                updateResult.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Index));
        }

        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            logger.LogError(
                "Could not invalidate sessions for user {UserId}: {Errors}",
                user.Id,
                string.Join(", ", stampResult.Errors.Select(error => error.Description)));
        }

        TempData["Success"] = $"{user.Email} was {(user.IsActive ? "activated" : "deactivated")}.";
        return RedirectToAction(nameof(Index));
    }
}
