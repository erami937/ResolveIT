using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Security;
using HelpDesk.Services;
using Xunit;

namespace HelpDesk.Tests;

public class TicketAuthorizationServiceTests
{
    private readonly TicketAuthorizationService _authorization = new();

    [Theory]
    [InlineData(TicketAccessAction.View)]
    [InlineData(TicketAccessAction.Comment)]
    [InlineData(TicketAccessAction.UpdateStatus)]
    public void AdminCanAccessEveryTicket(TicketAccessAction action)
    {
        var principal = CreatePrincipal("admin", RoleNames.Admin);

        Assert.True(_authorization.CanAccess(
            principal,
            new Ticket { EmployeeId = "employee", TechnicianId = "technician" },
            action));
    }

    [Theory]
    [InlineData(TicketAccessAction.View)]
    [InlineData(TicketAccessAction.Comment)]
    public void EmployeeCanAccessOnlyTheirOwnTickets(TicketAccessAction action)
    {
        var principal = CreatePrincipal("employee", RoleNames.Employee);

        Assert.True(_authorization.CanAccess(
            principal,
            new Ticket { EmployeeId = "employee" },
            action));
        Assert.False(_authorization.CanAccess(
            principal,
            new Ticket { EmployeeId = "other-employee" },
            action));
    }

    [Fact]
    public void EmployeeCannotChangeTicketStatus()
    {
        var principal = CreatePrincipal("employee", RoleNames.Employee);

        Assert.False(_authorization.CanAccess(
            principal,
            new Ticket { EmployeeId = "employee" },
            TicketAccessAction.UpdateStatus));
    }

    [Theory]
    [InlineData(TicketAccessAction.View)]
    [InlineData(TicketAccessAction.Comment)]
    [InlineData(TicketAccessAction.UpdateStatus)]
    public void TechnicianCanAccessOnlyAssignedTickets(TicketAccessAction action)
    {
        var principal = CreatePrincipal("technician", RoleNames.Technician);

        Assert.True(_authorization.CanAccess(
            principal,
            new Ticket { TechnicianId = "technician" },
            action));
        Assert.False(_authorization.CanAccess(
            principal,
            new Ticket { TechnicianId = "other-technician" },
            action));
    }

    [Fact]
    public void AnonymousPrincipalCannotAccessTicket()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.False(_authorization.CanAccess(
            principal,
            new Ticket(),
            TicketAccessAction.View));
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, string role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        ], "test");

        return new ClaimsPrincipal(identity);
    }
}
