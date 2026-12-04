using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using DashboardModel = ITHelpDesk.Pages.IndexModel;

namespace ITHelpDesk.Tests;

/// <summary>
/// Exercises the Help Desk Dashboard (home page) PageModel against a real (in-memory)
/// SQLite database with the app's migrations.
/// Demo tickets (newest first): #1-3 Open, #4-6 In Progress, #7-9 Resolved, #10-12 Closed.
/// Closed: #10 Hardware/Medium, #11 Other/High, #12 Software/Low.
/// </summary>
[TestClass]
public sealed class DashboardPageTests
{
    private static readonly DateTime SeedNowUtc = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    private SqliteConnection _connection = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        await using var db = NewDbContext();
        await db.Database.MigrateAsync();
    }

    [TestCleanup]
    public void Cleanup() => _connection.Dispose();

    [TestMethod]
    public async Task DemoData_TotalTickets_CountsEveryTicket()
    {
        await SeedDemoTicketsAsync();

        var page = await LoadAsync();

        Assert.AreEqual(12, page.TotalTickets);
    }

    [TestMethod]
    [DataRow(TicketStatus.Open, 3)]
    [DataRow(TicketStatus.InProgress, 3)]
    [DataRow(TicketStatus.Resolved, 3)]
    [DataRow(TicketStatus.Closed, 3)]
    public async Task DemoData_StatusCounts(TicketStatus status, int expected)
    {
        await SeedDemoTicketsAsync();

        var page = await LoadAsync();

        Assert.AreEqual(expected, page.StatusCounts[status]);
    }

    [TestMethod]
    public async Task StatusCounts_MatchStoredTickets_AndSumToTotal()
    {
        await AddTicketsAsync(
            (TicketCategory.Hardware, TicketPriority.Low, TicketStatus.Open),
            (TicketCategory.Hardware, TicketPriority.Low, TicketStatus.Open),
            (TicketCategory.Software, TicketPriority.High, TicketStatus.InProgress),
            (TicketCategory.Network, TicketPriority.Medium, TicketStatus.Closed));

        var page = await LoadAsync();

        Assert.AreEqual(4, page.TotalTickets);
        Assert.AreEqual(2, page.StatusCounts[TicketStatus.Open]);
        Assert.AreEqual(1, page.StatusCounts[TicketStatus.InProgress]);
        Assert.AreEqual(0, page.StatusCounts[TicketStatus.Resolved]);
        Assert.AreEqual(1, page.StatusCounts[TicketStatus.Closed]);
        Assert.AreEqual(page.TotalTickets, page.StatusCounts.Values.Sum());
    }

    [TestMethod]
    [DataRow(TicketCategory.Hardware, 2)]      // #1, #6 (#10 is Closed)
    [DataRow(TicketCategory.Software, 2)]      // #4, #8 (#12 is Closed)
    [DataRow(TicketCategory.Network, 2)]       // #2, #7
    [DataRow(TicketCategory.AccountAccess, 2)] // #5, #9
    [DataRow(TicketCategory.Other, 1)]         // #3 (#11 is Closed)
    public async Task DemoData_ActiveCountsByCategory(TicketCategory category, int expected)
    {
        await SeedDemoTicketsAsync();

        var page = await LoadAsync();

        Assert.AreEqual(expected, page.ActiveCountsByCategory[category]);
    }

    [TestMethod]
    [DataRow(TicketPriority.Low, 3)]    // #3, #6, #9 (#12 is Closed)
    [DataRow(TicketPriority.Medium, 3)] // #2, #5, #8 (#10 is Closed)
    [DataRow(TicketPriority.High, 3)]   // #1, #4, #7 (#11 is Closed)
    public async Task DemoData_ActiveCountsByPriority(TicketPriority priority, int expected)
    {
        await SeedDemoTicketsAsync();

        var page = await LoadAsync();

        Assert.AreEqual(expected, page.ActiveCountsByPriority[priority]);
    }

    [TestMethod]
    public async Task ActiveSummaries_IncludeOpenInProgressAndResolved_AndExcludeClosed()
    {
        await AddTicketsAsync(
            (TicketCategory.Network, TicketPriority.High, TicketStatus.Open),
            (TicketCategory.Network, TicketPriority.High, TicketStatus.InProgress),
            (TicketCategory.Network, TicketPriority.High, TicketStatus.Resolved),
            (TicketCategory.Network, TicketPriority.High, TicketStatus.Closed),
            (TicketCategory.Other, TicketPriority.Low, TicketStatus.Closed));

        var page = await LoadAsync();

        Assert.AreEqual(5, page.TotalTickets);
        Assert.AreEqual(3, page.ActiveTickets);
        Assert.AreEqual(3, page.ActiveCountsByCategory[TicketCategory.Network]);
        Assert.AreEqual(0, page.ActiveCountsByCategory[TicketCategory.Other]);
        Assert.AreEqual(3, page.ActiveCountsByPriority[TicketPriority.High]);
        Assert.AreEqual(0, page.ActiveCountsByPriority[TicketPriority.Low]);
        Assert.AreEqual(page.ActiveTickets, page.ActiveCountsByCategory.Values.Sum());
        Assert.AreEqual(page.ActiveTickets, page.ActiveCountsByPriority.Values.Sum());
    }

    [TestMethod]
    public async Task ActiveSummaries_IncludeCategoriesAndPrioritiesWithZeroTickets()
    {
        await AddTicketsAsync((TicketCategory.Software, TicketPriority.Medium, TicketStatus.Open));

        var page = await LoadAsync();

        CollectionAssert.AreEquivalent(Enum.GetValues<TicketCategory>(), page.ActiveCountsByCategory.Keys.ToArray());
        CollectionAssert.AreEquivalent(Enum.GetValues<TicketPriority>(), page.ActiveCountsByPriority.Keys.ToArray());
        CollectionAssert.AreEquivalent(Enum.GetValues<TicketStatus>(), page.StatusCounts.Keys.ToArray());

        foreach (var category in Enum.GetValues<TicketCategory>())
        {
            Assert.AreEqual(category == TicketCategory.Software ? 1 : 0, page.ActiveCountsByCategory[category], $"{category}");
        }

        foreach (var priority in Enum.GetValues<TicketPriority>())
        {
            Assert.AreEqual(priority == TicketPriority.Medium ? 1 : 0, page.ActiveCountsByPriority[priority], $"{priority}");
        }
    }

    [TestMethod]
    public async Task DemoData_RecentTickets_AreTheFiveNewestNewestFirst()
    {
        await SeedDemoTicketsAsync();

        var page = await LoadAsync();

        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, page.RecentTickets.Select(t => t.Id).ToArray());
    }

    [TestMethod]
    public async Task RecentTickets_OrderedByCreatedDateNotId_TiesNewestIdFirst()
    {
        // Inserted out of date order; #3 and #4 share a timestamp.
        await using (var db = NewDbContext())
        {
            db.Tickets.AddRange(
                NewTicket("A", SeedNowUtc.AddDays(-3)),  // #1
                NewTicket("B", SeedNowUtc),              // #2
                NewTicket("C", SeedNowUtc.AddDays(-1)),  // #3
                NewTicket("D", SeedNowUtc.AddDays(-1)),  // #4
                NewTicket("E", SeedNowUtc.AddDays(-10)), // #5
                NewTicket("F", SeedNowUtc.AddDays(-2)),  // #6
                NewTicket("G", SeedNowUtc.AddDays(-20))); // #7
            await db.SaveChangesAsync();
        }

        var page = await LoadAsync();

        CollectionAssert.AreEqual(new[] { 2, 4, 3, 6, 1 }, page.RecentTickets.Select(t => t.Id).ToArray());
    }

    [TestMethod]
    public async Task RecentTickets_FewerThanFive_ShowsAll()
    {
        await AddTicketsAsync(
            (TicketCategory.Hardware, TicketPriority.Low, TicketStatus.Open),
            (TicketCategory.Hardware, TicketPriority.Low, TicketStatus.Closed));

        var page = await LoadAsync();

        Assert.HasCount(2, page.RecentTickets);
    }

    [TestMethod]
    public async Task RecentTickets_IncludeClosedTickets()
    {
        await AddTicketsAsync((TicketCategory.Other, TicketPriority.High, TicketStatus.Closed));

        var page = await LoadAsync();

        Assert.AreEqual(TicketStatus.Closed, page.RecentTickets.Single().Status);
    }

    [TestMethod]
    public async Task EmptyDatabase_ShowsZeroForEverythingAndNoRecentTickets()
    {
        var page = await LoadAsync();

        Assert.AreEqual(0, page.TotalTickets);
        Assert.AreEqual(0, page.ActiveTickets);
        Assert.HasCount(4, page.StatusCounts);
        Assert.HasCount(5, page.ActiveCountsByCategory);
        Assert.HasCount(3, page.ActiveCountsByPriority);
        Assert.IsTrue(page.StatusCounts.Values.All(c => c == 0));
        Assert.IsTrue(page.ActiveCountsByCategory.Values.All(c => c == 0));
        Assert.IsTrue(page.ActiveCountsByPriority.Values.All(c => c == 0));
        Assert.IsEmpty(page.RecentTickets);
        Assert.AreEqual(0, page.PercentOfActive(0));
    }

    [TestMethod]
    public async Task Reload_ReflectsNewlySubmittedTicket()
    {
        await SeedDemoTicketsAsync();
        var before = await LoadAsync();

        await using (var db = NewDbContext())
        {
            db.Tickets.Add(Ticket.Create("Monitor flickering", "It flickers.", "Jordan Lee", "jordan.lee@example.com",
                TicketCategory.Other, TicketPriority.Low, SeedNowUtc.AddMinutes(1)));
            await db.SaveChangesAsync();
        }

        var after = await LoadAsync();

        Assert.AreEqual(before.TotalTickets + 1, after.TotalTickets);
        Assert.AreEqual(before.StatusCounts[TicketStatus.Open] + 1, after.StatusCounts[TicketStatus.Open]);
        Assert.AreEqual(before.ActiveTickets + 1, after.ActiveTickets);
        Assert.AreEqual(before.ActiveCountsByCategory[TicketCategory.Other] + 1, after.ActiveCountsByCategory[TicketCategory.Other]);
        Assert.AreEqual(before.ActiveCountsByPriority[TicketPriority.Low] + 1, after.ActiveCountsByPriority[TicketPriority.Low]);
        Assert.AreEqual(13, after.RecentTickets[0].Id);
        Assert.HasCount(5, after.RecentTickets);
    }

    [TestMethod]
    public async Task Reload_ReflectsStatusChanges_AndClosingRemovesFromActiveSummaries()
    {
        await SeedDemoTicketsAsync();

        // #1 is Open, Hardware, High.
        await ChangeStatusAsync(1, TicketStatus.InProgress);
        var inProgress = await LoadAsync();

        Assert.AreEqual(2, inProgress.StatusCounts[TicketStatus.Open]);
        Assert.AreEqual(4, inProgress.StatusCounts[TicketStatus.InProgress]);
        Assert.AreEqual(9, inProgress.ActiveTickets); // still active

        await ChangeStatusAsync(1, TicketStatus.Resolved);
        await ChangeStatusAsync(1, TicketStatus.Closed);
        var closed = await LoadAsync();

        Assert.AreEqual(12, closed.TotalTickets);
        Assert.AreEqual(3, closed.StatusCounts[TicketStatus.InProgress]);
        Assert.AreEqual(4, closed.StatusCounts[TicketStatus.Closed]);
        Assert.AreEqual(8, closed.ActiveTickets);
        Assert.AreEqual(1, closed.ActiveCountsByCategory[TicketCategory.Hardware]);
        Assert.AreEqual(2, closed.ActiveCountsByPriority[TicketPriority.High]);
        Assert.AreEqual(TicketStatus.Closed, closed.RecentTickets.Single(t => t.Id == 1).Status);
    }

    [TestMethod]
    public async Task Loading_DoesNotModifyTickets()
    {
        await SeedDemoTicketsAsync();
        var before = await SnapshotAsync();

        await LoadAsync();

        CollectionAssert.AreEqual(before, await SnapshotAsync());
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(1, 11)] // 1 of 9 = 11.1%
    [DataRow(2, 22)] // 2 of 9 = 22.2%
    [DataRow(9, 100)]
    public async Task PercentOfActive_IsRoundedShareOfActiveTickets(int count, int expected)
    {
        await SeedDemoTicketsAsync(); // 9 active tickets

        var page = await LoadAsync();

        Assert.AreEqual(expected, page.PercentOfActive(count));
    }

    private AppDbContext NewDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private async Task<DashboardModel> LoadAsync()
    {
        // A fresh context per load, as each request gets in the app.
        await using var db = NewDbContext();
        var page = new DashboardModel(db);
        await page.OnGetAsync();
        return page;
    }

    private async Task SeedDemoTicketsAsync()
    {
        await using var db = NewDbContext();
        await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc);
    }

    private async Task AddTicketsAsync(params (TicketCategory Category, TicketPriority Priority, TicketStatus Status)[] tickets)
    {
        await using var db = NewDbContext();
        var created = SeedNowUtc;
        foreach (var (category, priority, status) in tickets)
        {
            created = created.AddMinutes(-1);
            var ticket = Ticket.Create("Test ticket", "Details.", "Test Requester", "test@example.com", category, priority, created);
            MoveTo(ticket, status);
            db.Tickets.Add(ticket);
        }

        await db.SaveChangesAsync();
    }

    private async Task ChangeStatusAsync(int id, TicketStatus status)
    {
        await using var db = NewDbContext();
        var ticket = await db.Tickets.SingleAsync(t => t.Id == id);
        ticket.ChangeStatus(status, SeedNowUtc.AddMinutes(5));
        await db.SaveChangesAsync();
    }

    private async Task<List<(int, TicketStatus, DateTime)>> SnapshotAsync()
    {
        await using var db = NewDbContext();
        return (await db.Tickets.AsNoTracking().OrderBy(t => t.Id).ToListAsync())
            .Select(t => (t.Id, t.Status, t.UpdatedAt)).ToList();
    }

    private static Ticket NewTicket(string title, DateTime createdUtc) =>
        Ticket.Create(title, "Details.", "Test Requester", "test@example.com",
            TicketCategory.Hardware, TicketPriority.Medium, createdUtc);

    /// <summary>Moves a new (Open) ticket to <paramref name="status"/> through allowed transitions only.</summary>
    private static void MoveTo(Ticket ticket, TicketStatus status)
    {
        TicketStatus[] path = [TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed];
        foreach (var next in path.TakeWhile(_ => ticket.Status != status))
        {
            ticket.ChangeStatus(next, ticket.UpdatedAt.AddMinutes(1));
        }
    }
}
