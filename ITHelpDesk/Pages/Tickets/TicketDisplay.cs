using System.ComponentModel.DataAnnotations;
using System.Reflection;
using ITHelpDesk.Models;

namespace ITHelpDesk.Pages.Tickets;

/// <summary>
/// How ticket values are shown in the UI: enum display names, badge colors, and dates.
/// Shared by the ticket list and ticket details pages so they stay consistent.
/// </summary>
public static class TicketDisplay
{
    /// <summary>Server local time, e.g. "Dec 2, 2026 3:45 PM".</summary>
    public const string DateFormat = "MMM d, yyyy h:mm tt";

    /// <summary>The enum's [Display(Name)] if it has one (e.g. "In Progress"), otherwise its name.</summary>
    public static string Name(Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? value.ToString();

    /// <summary>Formats a UTC timestamp in server local time.</summary>
    public static string FormatDate(DateTime utc) => utc.ToLocalTime().ToString(DateFormat);

    public static string PriorityBadgeClass(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => "text-bg-secondary",
        TicketPriority.Medium => "text-bg-warning",
        TicketPriority.High => "text-bg-danger",
        _ => "text-bg-light",
    };

    public static string StatusBadgeClass(TicketStatus status) => status switch
    {
        TicketStatus.Open => "text-bg-primary",
        TicketStatus.InProgress => "text-bg-info",
        TicketStatus.Resolved => "text-bg-success",
        TicketStatus.Closed => "text-bg-dark",
        _ => "text-bg-light",
    };
}
