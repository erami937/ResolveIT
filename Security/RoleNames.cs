namespace HelpDesk.Security;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Technician = "Technician";
    public const string Employee = "Employee";
    public const string AllRoles = "Admin,Technician,Employee";

    public static readonly IReadOnlyList<string> All =
        new[] { Admin, Technician, Employee };

    public static bool IsValid(string? roleName)
    {
        return roleName is not null && All.Contains(roleName);
    }
}
