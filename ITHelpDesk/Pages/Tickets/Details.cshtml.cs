using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Pages.Tickets;

/// <summary>
/// Read-only ticket details. The status update form is added by a later feature.
/// </summary>
public class DetailsModel(AppDbContext db) : PageModel
{
    public Ticket Ticket { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
        {
            return NotFound();
        }

        Ticket = ticket;
        return Page();
    }
}
