using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Pages.Tickets;

/// <summary>
/// The ticket list, newest first. Search and filters come from the query string
/// (e.g. /Tickets?status=Open&amp;category=Network&amp;search=printer) and combine.
/// </summary>
public class IndexModel(AppDbContext db) : PageModel
{
    /// <summary>Case-insensitive partial match on title or requester name.</summary>
    [BindProperty(SupportsGet = true, Name = "search")]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true, Name = "status")]
    public TicketStatus? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "category")]
    public TicketCategory? Category { get; set; }

    public IReadOnlyList<Ticket> Tickets { get; private set; } = [];

    public bool HasFilters => Search is not null || Status is not null || Category is not null;

    public async Task OnGetAsync()
    {
        // Ignore blank searches and values that are not real statuses or categories (e.g. ?status=99).
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
        if (Status is { } s && !Enum.IsDefined(s))
        {
            Status = null;
        }

        if (Category is { } c && !Enum.IsDefined(c))
        {
            Category = null;
        }

        var query = db.Tickets.AsNoTracking();

        if (Status is { } status)
        {
            query = query.Where(t => t.Status == status);
        }

        if (Category is { } category)
        {
            query = query.Where(t => t.Category == category);
        }

        if (Search is not null)
        {
            // SQLite string comparison is case-sensitive, so compare lower-cased values.
            // SQLite's lower() only folds ASCII letters (stored "É" stays "É"), so also compare with the
            // search folded the same way; otherwise text with an accented capital could not be found even
            // when typed exactly as stored.
            var term = Search.ToLowerInvariant();
            var asciiFoldedTerm = string.Concat(Search.Select(c => char.IsAsciiLetterUpper(c) ? char.ToLowerInvariant(c) : c));
            query = query.Where(t =>
                t.Title.ToLower().Contains(term) || t.RequesterName.ToLower().Contains(term) ||
                t.Title.ToLower().Contains(asciiFoldedTerm) || t.RequesterName.ToLower().Contains(asciiFoldedTerm));
        }

        Tickets = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .ToListAsync();
    }
}
