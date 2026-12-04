using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Pages.Guides;

/// <summary>A single troubleshooting guide. An unknown id returns 404.</summary>
public class DetailsModel(AppDbContext db) : PageModel
{
    public TroubleshootingGuide Guide { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var guide = await db.TroubleshootingGuides.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);
        if (guide is null)
        {
            return NotFound();
        }

        Guide = guide;
        return Page();
    }
}
