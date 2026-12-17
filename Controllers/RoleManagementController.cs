using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.Services;
using HelpDesk.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class RoleManagementController(
    UserManager<ApplicationUser> userManager,
    RoleAssignmentService roleAssignmentService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .ToListAsync();

        var userRoles = new List<UserRoleViewModel>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            userRoles.Add(new UserRoleViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                CurrentRole = roles.Count == 0
                    ? "Unassigned"
                    : string.Join(", ", roles)
            });
        }

        return View(new RoleManagementViewModel { Users = userRoles });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(RoleAssignmentInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        if (!RoleNames.IsValid(input.RoleName))
        {
            return BadRequest("The selected role is invalid.");
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.Equals(input.UserId, currentUserId, StringComparison.Ordinal))
        {
            return Forbid();
        }

        var user = await userManager.FindByIdAsync(input.UserId);
        if (user is null)
        {
            return NotFound();
        }

        var result = await roleAssignmentService.SetRoleAsync(user, input.RoleName);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(
                " ",
                result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = $"The role for {user.Email} was updated.";
        return RedirectToAction(nameof(Index));
    }
}
