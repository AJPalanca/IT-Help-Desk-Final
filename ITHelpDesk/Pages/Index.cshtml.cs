using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Pages;

/// <summary>
/// The Help Desk Dashboard (home page): ticket counts by status, active ticket counts
/// by category and priority, and the five most recently created tickets.
/// All statistics are calculated from the database on every request.
/// </summary>
public class IndexModel(AppDbContext db) : PageModel
{
    public const int RecentTicketCount = 5;

    public int TotalTickets { get; private set; }

    /// <summary>Ticket counts for every status, including statuses with no tickets.</summary>
    public IReadOnlyDictionary<TicketStatus, int> StatusCounts { get; private set; } = new Dictionary<TicketStatus, int>();

    /// <summary>Active tickets: every ticket that is not Closed.</summary>
    public int ActiveTickets { get; private set; }

    /// <summary>Active ticket counts for every category, including categories with no tickets.</summary>
    public IReadOnlyDictionary<TicketCategory, int> ActiveCountsByCategory { get; private set; } = new Dictionary<TicketCategory, int>();

    /// <summary>Active ticket counts for every priority, including priorities with no tickets.</summary>
    public IReadOnlyDictionary<TicketPriority, int> ActiveCountsByPriority { get; private set; } = new Dictionary<TicketPriority, int>();

    /// <summary>The most recently created tickets, newest first.</summary>
    public IReadOnlyList<Ticket> RecentTickets { get; private set; } = [];

    public async Task OnGetAsync()
    {
        // One grouped query gives every count on the page from a single, consistent snapshot.
        // There are at most 4 x 5 x 3 = 60 groups, so the totals are summed in memory.
        var groups = await db.Tickets
            .AsNoTracking()
            .GroupBy(t => new { t.Status, t.Category, t.Priority })
            .Select(g => new { g.Key.Status, g.Key.Category, g.Key.Priority, Count = g.Count() })
            .ToListAsync();

        var active = groups.Where(g => g.Status != TicketStatus.Closed).ToList();

        TotalTickets = groups.Sum(g => g.Count);
        StatusCounts = Enum.GetValues<TicketStatus>()
            .ToDictionary(s => s, s => groups.Where(g => g.Status == s).Sum(g => g.Count));

        ActiveTickets = active.Sum(g => g.Count);
        ActiveCountsByCategory = Enum.GetValues<TicketCategory>()
            .ToDictionary(c => c, c => active.Where(g => g.Category == c).Sum(g => g.Count));
        ActiveCountsByPriority = Enum.GetValues<TicketPriority>()
            .ToDictionary(p => p, p => active.Where(g => g.Priority == p).Sum(g => g.Count));

        // Same ordering as the ticket list, so the dashboard and /Tickets agree on "newest".
        RecentTickets = await db.Tickets
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Take(RecentTicketCount)
            .ToListAsync();
    }

    /// <summary>The share of active tickets, as a whole-number percentage (0 when there are none).</summary>
    public int PercentOfActive(int count) =>
        ActiveTickets == 0 ? 0 : (int)Math.Round(count * 100.0 / ActiveTickets, MidpointRounding.AwayFromZero);
}
