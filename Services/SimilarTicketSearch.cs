using HelpDesk.Models;

namespace HelpDesk.Services;

public static class SuggestionActions
{
    public const string Accepted = "SolutionAccepted";

    public const string Declined = "SolutionDeclined";
}

public sealed class SimilarSolutionLine
{
    public string RoleLabel { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}

public sealed class SimilarTicketMatch
{
    public int TicketId { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public int Score { get; init; }

    public IReadOnlyList<SimilarSolutionLine> SolutionLines { get; init; } =
        Array.Empty<SimilarSolutionLine>();
}

public static class SimilarTicketSearch
{
    public const int MinimumScore = 2;

    public const int MaximumResults = 3;

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "avec", "cette", "dans", "des", "does", "dont", "from", "have", "les",
        "mais", "mon", "pour", "that", "the", "this", "une", "with", "your"
    };

    public static IReadOnlyList<string> Tokenize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        return text
            .Split(
                [' ', '\t', '\r', '\n', ',', '.', ';', ':', '!', '?', '(', ')',
                    '"', '\'', '/', '\\', '-', '_'],
                StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Trim().ToLowerInvariant())
            .Where(word => word.Length >= 4 && !StopWords.Contains(word))
            .Distinct()
            .ToList();
    }

    public static IReadOnlyList<SimilarTicketMatch> Find(
        IEnumerable<Ticket> candidates,
        string title,
        string description,
        IReadOnlySet<string> technicianUserIds)
    {
        var tokens = Tokenize($"{title} {description}");
        if (tokens.Count == 0)
        {
            return Array.Empty<SimilarTicketMatch>();
        }

        return candidates
            .Where(ticket =>
                ticket.Status is TicketStatus.Resolved or TicketStatus.Closed)
            .Select(ticket => new
            {
                Ticket = ticket,
                Score = Score(ticket.Title, ticket.Description, tokens)
            })
            .Where(item => item.Score >= MinimumScore)
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Ticket.Status == TicketStatus.Resolved)
            .ThenByDescending(item => item.Ticket.UpdatedAt ?? item.Ticket.CreatedAt)
            .ThenBy(item => item.Ticket.Id)
            .Take(MaximumResults)
            .Select(item => new SimilarTicketMatch
            {
                TicketId = item.Ticket.Id,
                ReferenceNumber = item.Ticket.ReferenceNumber,
                Title = item.Ticket.Title,
                Score = item.Score,
                SolutionLines = GetSolutionLines(item.Ticket, technicianUserIds)
            })
            .ToList();
    }

    public static int Score(
        string title,
        string description,
        IReadOnlyList<string> tokens)
    {
        var titleTokens = Tokenize(title).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var bodyTokens = Tokenize($"{title} {description}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var score = 0;

        foreach (var token in tokens)
        {
            if (titleTokens.Contains(token))
            {
                score += 2;
            }
            else if (bodyTokens.Contains(token))
            {
                score += 1;
            }
        }

        return score;
    }

    private static IReadOnlyList<SimilarSolutionLine> GetSolutionLines(
        Ticket ticket,
        IReadOnlySet<string> technicianUserIds)
    {
        return ticket.Comments
            .Where(comment => technicianUserIds.Contains(comment.UserId))
            .Where(comment => !string.IsNullOrWhiteSpace(comment.Content))
            .OrderBy(comment => comment.CreatedAt)
            .Take(6)
            .Select(comment => new SimilarSolutionLine
            {
                RoleLabel = "Technician",
                Content = comment.Content.Trim(),
                CreatedAt = comment.CreatedAt
            })
            .ToList();
    }
}
