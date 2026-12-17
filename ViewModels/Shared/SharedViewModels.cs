namespace HelpDesk.ViewModels.Shared;

public sealed class PageHeaderViewModel
{
    public string Title { get; init; } = string.Empty;

    public string? Subtitle { get; init; }

    public string? ActionText { get; init; }

    public string? ActionController { get; init; }

    public string? ActionName { get; init; }

    public string ActionCssClass { get; init; } = "resolveit-btn resolveit-btn-primary";
}

public sealed class StatCardViewModel
{
    public string Title { get; init; } = string.Empty;

    public int Value { get; init; }

    public string Icon { get; init; } = "chart";

    public string Color { get; init; } = "blue";

    public string? Subtitle { get; init; }
}

public sealed class EmptyStateViewModel
{
    public string Title { get; init; } = "Nothing to show";

    public string Message { get; init; } = "There are no records to display.";

    public string Icon { get; init; } = "inbox";
}
