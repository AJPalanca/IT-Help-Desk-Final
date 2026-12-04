using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Pages.Guides;

/// <summary>
/// The troubleshooting guide list. The optional category filter comes from the
/// query string (e.g. /Guides?category=Network).
/// </summary>
public class IndexModel(AppDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "category")]
    public TicketCategory? Category { get; set; }

    public IReadOnlyList<TroubleshootingGuide> Guides { get; private set; } = [];

    public bool HasFilters => Category is not null;

    public async Task OnGetAsync()
    {
        // Ignore values that are not real categories (e.g. ?category=99).
        if (Category is { } c && !Enum.IsDefined(c))
        {
            Category = null;
        }

        var query = db.TroubleshootingGuides.AsNoTracking();

        if (Category is { } category)
        {
            query = query.Where(g => g.Category == category);
        }

        Guides = await query.OrderBy(g => g.Id).ToListAsync();
    }
}
