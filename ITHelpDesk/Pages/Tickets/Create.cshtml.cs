using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ITHelpDesk.Pages.Tickets;

public class CreateModel(AppDbContext db) : PageModel
{
    [BindProperty]
    public TicketInputModel Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var ticket = Ticket.Create(
            Input.Title.Trim(),
            Input.Description.Trim(),
            Input.RequesterName.Trim(),
            Input.RequesterEmail.Trim(),
            Input.Category!.Value,
            Input.Priority!.Value,
            DateTime.UtcNow);

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] =
            $"Ticket #{ticket.Id} submitted successfully. Keep this number to track your request.";

        // Post-Redirect-GET: refreshing the details page cannot resubmit the form.
        return RedirectToPage("Details", new { id = ticket.Id });
    }
}
