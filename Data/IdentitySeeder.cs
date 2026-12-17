using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.Services;
using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Data;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager,
        ILogger logger)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create the {roleName} role: " +
                    string.Join(", ", result.Errors.Select(error => error.Description)));
            }

            logger.LogInformation("Created the {Role} role.", roleName);
        }
    }

    public static async Task SeedDevelopmentAdminAsync(
        IConfiguration configuration,
        UserManager<ApplicationUser> userManager,
        RoleAssignmentService roleAssignmentService,
        ILogger logger)
    {
        var email = configuration["DevelopmentAdmin:Email"]?.Trim();
        var password = configuration["DevelopmentAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) &&
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "DevelopmentAdmin:Email and DevelopmentAdmin:Password must both be configured.");
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            var existingRoleResult = await roleAssignmentService.SetRoleAsync(
                existingUser,
                RoleNames.Admin);

            if (!existingRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the Admin role to the configured initial Admin account: " +
                    string.Join(", ", existingRoleResult.Errors.Select(error => error.Description)));
            }

            logger.LogInformation(
                "The configured initial Admin account was found and assigned the Admin role.");
            return;
        }

        var user = new ApplicationUser
        {
            FirstName = configuration["DevelopmentAdmin:FirstName"]?.Trim() ?? "Temporary",
            LastName = configuration["DevelopmentAdmin:LastName"]?.Trim() ?? "Administrator",
            Email = email,
            UserName = email,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not create the configured initial Admin account: " +
                string.Join(", ", createResult.Errors.Select(error => error.Description)));
        }

        var roleResult = await roleAssignmentService.SetRoleAsync(
            user,
            RoleNames.Admin);

        if (!roleResult.Succeeded)
        {
            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                logger.LogError(
                    "Could not remove the initial Admin account after role assignment failed.");
            }

            throw new InvalidOperationException(
                "Could not assign the Admin role to the configured initial Admin account: " +
                string.Join(", ", roleResult.Errors.Select(error => error.Description)));
        }

        logger.LogInformation("Created the configured development Admin account.");
    }
}
