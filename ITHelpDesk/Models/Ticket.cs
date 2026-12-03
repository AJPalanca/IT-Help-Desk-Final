namespace ITHelpDesk.Models;

/// <summary>
/// A single IT support request submitted by a requester.
/// Creation defaults and status transition rules are enforced here, as pure C#.
/// </summary>
public class Ticket
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 2000;
    public const int RequesterNameMaxLength = 100;
    public const int RequesterEmailMaxLength = 200;

    private static readonly IReadOnlyDictionary<TicketStatus, TicketStatus[]> AllowedTransitions =
        new Dictionary<TicketStatus, TicketStatus[]>
        {
            [TicketStatus.Open] = [TicketStatus.InProgress],
            [TicketStatus.InProgress] = [TicketStatus.Resolved],
            [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.InProgress],
            [TicketStatus.Closed] = [],
        };

    // Used by EF Core when materializing tickets from the database.
    private Ticket()
    {
    }

    public int Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string RequesterName { get; private set; } = string.Empty;

    public string RequesterEmail { get; private set; } = string.Empty;

    public TicketCategory Category { get; private set; }

    public TicketPriority Priority { get; private set; }

    public TicketStatus Status { get; private set; }

    /// <summary>When the ticket was created (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>When the ticket was last changed (UTC).</summary>
    public DateTime UpdatedAt { get; private set; }

    /// <summary>
    /// Creates a new ticket. Status is Open and CreatedAt and UpdatedAt are both <paramref name="utcNow"/>.
    /// </summary>
    public static Ticket Create(
        string title,
        string description,
        string requesterName,
        string requesterEmail,
        TicketCategory category,
        TicketPriority priority,
        DateTime utcNow)
    {
        return new Ticket
        {
            Title = title,
            Description = description,
            RequesterName = requesterName,
            RequesterEmail = requesterEmail,
            Category = category,
            Priority = priority,
            Status = TicketStatus.Open,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
        };
    }

    /// <summary>Returns the statuses a ticket in <paramref name="status"/> may move to.</summary>
    public static IReadOnlyList<TicketStatus> GetAllowedTransitions(TicketStatus status)
    {
        return AllowedTransitions.TryGetValue(status, out var targets) ? targets : [];
    }

    /// <summary>
    /// Moves the ticket to <paramref name="newStatus"/>.
    /// The same status is a no-op that leaves UpdatedAt unchanged.
    /// An allowed transition sets Status and UpdatedAt = <paramref name="utcNow"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The transition is not allowed. The ticket is left unchanged.</exception>
    public void ChangeStatus(TicketStatus newStatus, DateTime utcNow)
    {
        if (newStatus == Status)
        {
            return;
        }

        if (!GetAllowedTransitions(Status).Contains(newStatus))
        {
            throw new InvalidOperationException(
                $"A ticket cannot move from {Status} to {newStatus}.");
        }

        Status = newStatus;
        UpdatedAt = utcNow;
    }
}
