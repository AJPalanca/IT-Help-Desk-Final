using ITHelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Data;

/// <summary>
/// Seeds the 12 fictional demo tickets. Timestamps are relative to the current UTC time,
/// which is why this runs at startup instead of using HasData.
/// </summary>
public static class SeedData
{
    /// <summary>
    /// Inserts the demo tickets only when the Tickets table is empty.
    /// Existing tickets are never inserted over, modified, or deleted.
    /// </summary>
    public static async Task SeedDemoTicketsAsync(AppDbContext db, DateTime utcNow)
    {
        if (await db.Tickets.AnyAsync())
        {
            return;
        }

        db.Tickets.AddRange(CreateDemoTickets(utcNow));
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Builds the demo tickets, covering every category, priority, and status.
    /// Each ticket reaches its status through allowed transitions only.
    /// </summary>
    public static IReadOnlyList<Ticket> CreateDemoTickets(DateTime utcNow)
    {
        return
        [
            // Open
            Demo(utcNow, created: TimeSpan.FromHours(2),
                "Laptop will not power on",
                "My laptop does not turn on, even when plugged in.\nThe charging light does not come on.",
                "Maria Lopez", "maria.lopez@example.com",
                TicketCategory.Hardware, TicketPriority.High),

            Demo(utcNow, created: TimeSpan.FromHours(6),
                "VPN disconnects every few minutes",
                "When working from home, the VPN drops roughly every 10 minutes and I have to reconnect.",
                "James Carter", "james.carter@example.com",
                TicketCategory.Network, TicketPriority.Medium),

            Demo(utcNow, created: TimeSpan.FromDays(1),
                "Request for a second monitor",
                "I would like a second monitor for my desk to help with spreadsheet work.",
                "Priya Shah", "priya.shah@example.com",
                TicketCategory.Other, TicketPriority.Low),

            // In Progress
            Demo(utcNow, created: TimeSpan.FromDays(2),
                "Outlook crashes on startup",
                "Outlook closes immediately after opening.\nThis started after this morning's update.",
                "Daniel Kim", "daniel.kim@example.com",
                TicketCategory.Software, TicketPriority.High,
                (TicketStatus.InProgress, TimeSpan.FromDays(1))),

            Demo(utcNow, created: TimeSpan.FromDays(3),
                "Locked out of the HR portal",
                "My account was locked after too many sign-in attempts. I need access to submit my timesheet.",
                "Sophie Martin", "sophie.martin@example.com",
                TicketCategory.AccountAccess, TicketPriority.Medium,
                (TicketStatus.InProgress, TimeSpan.FromDays(2))),

            Demo(utcNow, created: TimeSpan.FromDays(4),
                "Keyboard keys sticking",
                "Several keys on my keyboard stick and repeat characters.",
                "Liam O'Connor", "liam.oconnor@example.com",
                TicketCategory.Hardware, TicketPriority.Low,
                (TicketStatus.InProgress, TimeSpan.FromDays(3))),

            // Resolved
            Demo(utcNow, created: TimeSpan.FromDays(5),
                "No Wi-Fi in Conference Room B",
                "Laptops cannot find the office Wi-Fi network in Conference Room B.",
                "Aisha Bello", "aisha.bello@example.com",
                TicketCategory.Network, TicketPriority.High,
                (TicketStatus.InProgress, TimeSpan.FromDays(5) - TimeSpan.FromHours(2)),
                (TicketStatus.Resolved, TimeSpan.FromDays(4))),

            Demo(utcNow, created: TimeSpan.FromDays(6),
                "Excel add-in missing",
                "The reporting add-in no longer appears on the Excel ribbon.",
                "Tom Becker", "tom.becker@example.com",
                TicketCategory.Software, TicketPriority.Medium,
                (TicketStatus.InProgress, TimeSpan.FromDays(5)),
                (TicketStatus.Resolved, TimeSpan.FromDays(4))),

            Demo(utcNow, created: TimeSpan.FromDays(7),
                "Need access to the Marketing shared drive",
                "I recently joined the Marketing team and need access to the team's shared drive.",
                "Elena Rossi", "elena.rossi@example.com",
                TicketCategory.AccountAccess, TicketPriority.Low,
                (TicketStatus.InProgress, TimeSpan.FromDays(6)),
                (TicketStatus.Resolved, TimeSpan.FromDays(5))),

            // Closed
            Demo(utcNow, created: TimeSpan.FromDays(10),
                "Third-floor printer keeps jamming",
                "The shared printer on the third floor jams on almost every print job.",
                "Noah Fischer", "noah.fischer@example.com",
                TicketCategory.Hardware, TicketPriority.Medium,
                (TicketStatus.InProgress, TimeSpan.FromDays(9)),
                (TicketStatus.Resolved, TimeSpan.FromDays(8)),
                (TicketStatus.Closed, TimeSpan.FromDays(7))),

            Demo(utcNow, created: TimeSpan.FromDays(12),
                "Projector not displaying in Training Room",
                "The projector turns on but shows \"No Signal\" when a laptop is connected.",
                "Grace Turner", "grace.turner@example.com",
                TicketCategory.Other, TicketPriority.High,
                (TicketStatus.InProgress, TimeSpan.FromDays(12) - TimeSpan.FromHours(1)),
                (TicketStatus.Resolved, TimeSpan.FromDays(11)),
                (TicketStatus.Closed, TimeSpan.FromDays(10))),

            Demo(utcNow, created: TimeSpan.FromDays(14),
                "Install a PDF reader",
                "Please install a PDF reader on my workstation so I can open supplier invoices.",
                "Omar Haddad", "omar.haddad@example.com",
                TicketCategory.Software, TicketPriority.Low,
                (TicketStatus.InProgress, TimeSpan.FromDays(13)),
                (TicketStatus.Resolved, TimeSpan.FromDays(13) - TimeSpan.FromHours(3)),
                (TicketStatus.Closed, TimeSpan.FromDays(12))),
        ];
    }

    private static Ticket Demo(
        DateTime utcNow,
        TimeSpan created,
        string title,
        string description,
        string requesterName,
        string requesterEmail,
        TicketCategory category,
        TicketPriority priority,
        params (TicketStatus Status, TimeSpan Ago)[] transitions)
    {
        var ticket = Ticket.Create(title, description, requesterName, requesterEmail, category, priority, utcNow - created);

        foreach (var (status, ago) in transitions)
        {
            ticket.ChangeStatus(status, utcNow - ago);
        }

        return ticket;
    }
}
