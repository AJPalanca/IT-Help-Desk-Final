using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Models;

/// <summary>Area of the problem. Shared by Tickets and Troubleshooting Guides.</summary>
public enum TicketCategory
{
    Hardware,
    Software,
    Network,

    [Display(Name = "Account/Access")]
    AccountAccess,

    Other
}
