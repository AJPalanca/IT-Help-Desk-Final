using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Pages.Tickets;

/// <summary>
/// Ticket details, plus the status update form. Transition rules live in
/// <see cref="Ticket.GetAllowedTransitions"/> and <see cref="Ticket.ChangeStatus"/>.
/// </summary>
public class DetailsModel(AppDbContext db) : PageModel
{
    public Ticket Ticket { get; private set; } = null!;

    /// <summary>The statuses offered in the dropdown: only the allowed next statuses.</summary>
    public IReadOnlyList<TicketStatus> AllowedTransitions { get; private set; } = [];

    /// <summary>The status chosen in the form. Only this value is bound from the POST.</summary>
    [BindProperty]
    public TicketStatus? NewStatus { get; set; }

    public bool IsClosed => Ticket.Status == TicketStatus.Closed;

    /// <summary>The validation message for a rejected status change, if any.</summary>
    public string? StatusError =>
        ModelState.TryGetValue(nameof(NewStatus), out var entry) && entry.Errors.Count > 0
            ? entry.Errors[0].ErrorMessage
            : null;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
        {
            return NotFound();
        }

        return ShowPage(ticket);
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
        {
            return NotFound();
        }

        // Missing, unparseable, or undefined values (e.g. a tampered form) never reach the entity.
        if (!ModelState.IsValid || NewStatus is not { } newStatus || !Enum.IsDefined(newStatus))
        {
            ModelState.Remove(nameof(NewStatus));
            ModelState.AddModelError(nameof(NewStatus), "Please select a valid new status.");
            return ShowPage(ticket);
        }

        var previousStatus = ticket.Status;
        try
        {
            ticket.ChangeStatus(newStatus, DateTime.UtcNow);
        }
        catch (InvalidOperationException)
        {
            // The entity rejected the transition and left the ticket unchanged; nothing is saved.
            ModelState.AddModelError(nameof(NewStatus), previousStatus == TicketStatus.Closed
                ? "This ticket is closed, so its status cannot be changed."
                : $"A ticket that is {TicketDisplay.Name(previousStatus)} cannot be moved to " +
                  $"{TicketDisplay.Name(newStatus)}. Choose one of the statuses offered.");
            return ShowPage(ticket);
        }

        if (ticket.Status == previousStatus)
        {
            // Same status: ChangeStatus was a no-op, so there is nothing to save.
            TempData["InfoMessage"] =
                $"The ticket is already {TicketDisplay.Name(previousStatus)}. No changes were made.";
        }
        else
        {
            await db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Status updated to {TicketDisplay.Name(ticket.Status)}.";
        }

        // Post-Redirect-GET: refreshing the page cannot resubmit the form.
        return RedirectToPage("Details", new { id });
    }

    private PageResult ShowPage(Ticket ticket)
    {
        Ticket = ticket;
        AllowedTransitions = Ticket.GetAllowedTransitions(ticket.Status);
        return Page();
    }
}
