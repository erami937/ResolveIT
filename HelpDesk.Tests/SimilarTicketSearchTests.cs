using HelpDesk.Models;
using HelpDesk.Services;
using Xunit;

namespace HelpDesk.Tests;

public class SimilarTicketSearchTests
{
    [Fact]
    public void Tokenize_RemovesShortWordsAndNormalizesCase()
    {
        var tokens = SimilarTicketSearch.Tokenize("Réseau WIFI et panne!");

        Assert.Equal(["réseau", "wifi", "panne"], tokens);
    }

    [Fact]
    public void Score_WeightsTitleMatchesMoreThanDescriptionMatches()
    {
        var score = SimilarTicketSearch.Score(
            "Panne réseau",
            "Connexion intermittente",
            ["réseau", "connexion", "intermittente"]);

        Assert.Equal(4, score);
    }

    [Fact]
    public void Find_RequiresResolvedOrClosedTicketsAndPrefersResolvedOnTies()
    {
        var tickets = new[]
        {
            CreateTicket(1, TicketStatus.Closed, "Panne réseau", "Connexion intermittente",
                DateTime.UtcNow.AddDays(2)),
            CreateTicket(2, TicketStatus.Resolved, "Panne réseau", "Connexion intermittente",
                DateTime.UtcNow),
            CreateTicket(3, TicketStatus.Open, "Panne réseau", "Connexion intermittente",
                DateTime.UtcNow.AddDays(3))
        };

        var matches = SimilarTicketSearch.Find(
            tickets,
            "Panne réseau",
            "Connexion intermittente",
            new HashSet<string>());

        Assert.Equal([2, 1], matches.Select(match => match.TicketId));
    }

    [Fact]
    public void Find_OnlyReturnsTechnicianCommentsAsHistoricalSolutions()
    {
        var ticket = CreateTicket(
            1,
            TicketStatus.Resolved,
            "Panne réseau",
            "Connexion intermittente",
            DateTime.UtcNow);
        ticket.EmployeeId = "previous-employee";
        ticket.Comments =
        [
            new Comment
            {
                UserId = "previous-employee",
                Content = "Employee-private information."
            },
            new Comment
            {
                UserId = "admin",
                Content = "Internal administrative note."
            },
            new Comment
            {
                UserId = "technician",
                Content = "Restart the network switch."
            }
        ];

        var matches = SimilarTicketSearch.Find(
            [ticket],
            "Panne réseau",
            "Connexion intermittente",
            new HashSet<string>(["technician"], StringComparer.Ordinal));

        var solution = Assert.Single(Assert.Single(matches).SolutionLines);
        Assert.Equal("Technician", solution.RoleLabel);
        Assert.Equal("Restart the network switch.", solution.Content);
    }

    private static Ticket CreateTicket(
        int id,
        TicketStatus status,
        string title,
        string description,
        DateTime updatedAt)
    {
        return new Ticket
        {
            Id = id,
            ReferenceNumber = $"HD-{id}",
            Status = status,
            Title = title,
            Description = description,
            UpdatedAt = updatedAt
        };
    }
}
