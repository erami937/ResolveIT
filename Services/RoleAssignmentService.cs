using HelpDesk.Models;
using HelpDesk.Security;
using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Services;

public sealed class RoleAssignmentService(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    ILogger<RoleAssignmentService> logger)
{
    public async Task<IdentityResult> SetRoleAsync(
        ApplicationUser user,
        string roleName)
    {
        if (!RoleNames.IsValid(roleName))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "InvalidRole",
                Description = "The selected role is invalid."
            });
        }

        if (!await roleManager.RoleExistsAsync(roleName))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "RoleNotFound",
                Description = $"The {roleName} role does not exist."
            });
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count == 1 && currentRoles[0] == roleName)
        {
            return IdentityResult.Success;
        }

        var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
        {
            return removeResult;
        }

        var addResult = await userManager.AddToRoleAsync(user, roleName);
        if (addResult.Succeeded)
        {
            var stampResult = await userManager.UpdateSecurityStampAsync(user);
            if (stampResult.Succeeded)
            {
                return addResult;
            }

            logger.LogError(
                "Role assignment succeeded but security stamp update failed for user {UserId}. Restoring previous roles.",
                user.Id);

            var rollbackResult = await userManager.RemoveFromRoleAsync(user, roleName);
            if (rollbackResult.Succeeded)
            {
                await userManager.AddToRolesAsync(user, currentRoles);
            }

            return stampResult;
        }

        logger.LogError(
            "Could not assign role {Role} to user {UserId}. Restoring previous roles.",
            roleName,
            user.Id);

        var restoreResult = await userManager.AddToRolesAsync(user, currentRoles);
        if (!restoreResult.Succeeded)
        {
            logger.LogError(
                "Could not restore previous roles for user {UserId}: {Errors}",
                user.Id,
                string.Join(", ", restoreResult.Errors.Select(error => error.Description)));
        }

        return addResult;
    }
}
