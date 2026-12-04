namespace ITHelpDesk.Models;

/// <summary>
/// A read-only self-service article with step-by-step fixes for a common problem,
/// tagged with a <see cref="TicketCategory"/>. Guides are seeded through migrations and
/// cannot be created, edited, or deleted in the application.
/// </summary>
public class TroubleshootingGuide
{
    public const int TitleMaxLength = 150;
    public const int SummaryMaxLength = 300;

    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public TicketCategory Category { get; set; }

    /// <summary>A short description of the problem the guide solves, shown on the list page.</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Plain text (no HTML or Markdown): numbered steps separated by line breaks.</summary>
    public string Content { get; set; } = string.Empty;
}
