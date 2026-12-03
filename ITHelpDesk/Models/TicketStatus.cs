using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Models;

/// <summary>Lifecycle stage of a ticket.</summary>
public enum TicketStatus
{
    Open,

    [Display(Name = "In Progress")]
    InProgress,

    Resolved,
    Closed
}
