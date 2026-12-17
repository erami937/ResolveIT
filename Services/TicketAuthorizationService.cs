using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Security;

namespace HelpDesk.Services;

public enum TicketAccessAction
{
    View,
    Comment,
    UpdateStatus
}

public sealed class TicketAuthorizationService
{
    public bool CanAccess(
        ClaimsPrincipal principal,
        Ticket ticket,
        TicketAccessAction action)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (principal.IsInRole(RoleNames.Admin))
        {
            return true;
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (principal.IsInRole(RoleNames.Technician))
        {
            return string.Equals(
                ticket.TechnicianId,
                userId,
                StringComparison.Ordinal);
        }

        if (principal.IsInRole(RoleNames.Employee))
        {
            return action != TicketAccessAction.UpdateStatus &&
                string.Equals(
                    ticket.EmployeeId,
                    userId,
                    StringComparison.Ordinal);
        }

        return false;
    }
}
