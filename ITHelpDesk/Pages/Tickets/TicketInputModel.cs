using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Models;

namespace ITHelpDesk.Pages.Tickets;

/// <summary>
/// The fields a requester may enter when submitting a ticket.
/// Kept separate from <see cref="Ticket"/> so that system-set fields
/// (Id, Status, CreatedAt, UpdatedAt) can never be bound from form input.
/// </summary>
public class TicketInputModel
{
    [Required(ErrorMessage = "Please enter a title.")]
    [StringLength(Ticket.TitleMaxLength, ErrorMessage = "Title must be {1} characters or fewer.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Line breaks are stored as "\n". Browsers submit each textarea line break as "\r\n" but
    /// count it as one character in the client-side length check, so it is normalized here,
    /// before validation, to make the server count the same way as the browser.
    /// </summary>
    [Required(ErrorMessage = "Please describe the problem.")]
    [StringLength(Ticket.DescriptionMaxLength, ErrorMessage = "Description must be {1} characters or fewer.")]
    public string Description { get; set => field = value?.Replace("\r\n", "\n") ?? string.Empty; } = string.Empty;

    [Display(Name = "Requester Name")]
    [Required(ErrorMessage = "Please enter your name.")]
    [StringLength(Ticket.RequesterNameMaxLength, ErrorMessage = "Name must be {1} characters or fewer.")]
    public string RequesterName { get; set; } = string.Empty;

    [Display(Name = "Requester Email")]
    [Required(ErrorMessage = "Please enter your email address.")]
    [StringLength(Ticket.RequesterEmailMaxLength, ErrorMessage = "Email must be {1} characters or fewer.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string RequesterEmail { get; set; } = string.Empty;

    // Nullable with no default, so the requester must explicitly choose a category.
    [Required(ErrorMessage = "Please select a category.")]
    public TicketCategory? Category { get; set; }

    [Required(ErrorMessage = "Please select a priority.")]
    public TicketPriority? Priority { get; set; } = TicketPriority.Medium;
}
