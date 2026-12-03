using ITHelpDesk.Data;
using ITHelpDesk.Models;
using ITHelpDesk.Pages.Tickets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

/// <summary>
/// Exercises the status update on the Ticket Details PageModel against a real
/// (in-memory) SQLite database with the app's migrations and the 12 demo tickets.
/// Demo tickets: #1-3 Open, #4-6 In Progress, #7-9 Resolved, #10-12 Closed.
/// </summary>
[TestClass]
public sealed class TicketStatusUpdatePageTests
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
        await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc);
    }

    [TestCleanup]
    public void Cleanup() => _connection.Dispose();

    [TestMethod]
    [DataRow(1, new[] { TicketStatus.InProgress })]
    [DataRow(4, new[] { TicketStatus.Resolved })]
    [DataRow(7, new[] { TicketStatus.Closed, TicketStatus.InProgress })]
    [DataRow(10, new TicketStatus[0])]
    public async Task Get_OffersOnlyAllowedTransitions(int id, TicketStatus[] expected)
    {
        await using var db = NewDbContext();
        var page = NewPage(db);

        Assert.IsInstanceOfType<PageResult>(await page.OnGetAsync(id));

        CollectionAssert.AreEqual(expected, page.AllowedTransitions.ToArray());
        Assert.AreEqual(id >= 10, page.IsClosed);
        Assert.IsNull(page.StatusError);
    }

    [TestMethod]
    [DataRow(1, TicketStatus.Open, TicketStatus.InProgress)]
    [DataRow(4, TicketStatus.InProgress, TicketStatus.Resolved)]
    [DataRow(7, TicketStatus.Resolved, TicketStatus.Closed)]
    [DataRow(7, TicketStatus.Resolved, TicketStatus.InProgress)] // reopen
    public async Task ValidTransition_SavesStatusAndUpdatedAt_AndRedirectsWithMessage(
        int id, TicketStatus from, TicketStatus to)
    {
        var original = await LoadTicketAsync(id);
        Assert.AreEqual(from, original.Status);

        var before = DateTime.UtcNow;
        IActionResult result;
        DetailsModel page;
        await using (var db = NewDbContext())
        {
            page = NewPage(db, to);
            result = await page.OnPostAsync(id);
        }
        var after = DateTime.UtcNow;

        var redirect = Assert.IsInstanceOfType<RedirectToPageResult>(result);
        Assert.AreEqual("Details", redirect.PageName);
        Assert.AreEqual(id, redirect.RouteValues!["id"]);
        Assert.AreEqual($"Status updated to {TicketDisplay.Name(to)}.", page.TempData["SuccessMessage"]);

        var saved = await LoadTicketAsync(id);
        Assert.AreEqual(to, saved.Status);
        Assert.AreEqual(DateTimeKind.Utc, saved.UpdatedAt.Kind);
        Assert.IsTrue(saved.UpdatedAt >= before && saved.UpdatedAt <= after, "UpdatedAt should be the change time.");
        AssertOtherFieldsUnchanged(original, saved);
    }

    [TestMethod]
    [DataRow(1, TicketStatus.Resolved)]   // skips In Progress
    [DataRow(1, TicketStatus.Closed)]     // skips two steps
    [DataRow(4, TicketStatus.Open)]       // backward
    [DataRow(4, TicketStatus.Closed)]     // skips Resolved
    [DataRow(7, TicketStatus.Open)]       // backward past In Progress
    public async Task InvalidTransition_ShowsValidationMessage_AndLeavesTicketUnchanged(int id, TicketStatus to)
    {
        var original = await LoadTicketAsync(id);

        await using (var db = NewDbContext())
        {
            var page = NewPage(db, to);

            var result = await page.OnPostAsync(id);

            Assert.IsInstanceOfType<PageResult>(result);
            Assert.AreEqual(
                $"A ticket that is {TicketDisplay.Name(original.Status)} cannot be moved to " +
                $"{TicketDisplay.Name(to)}. Choose one of the statuses offered.",
                page.StatusError);
            Assert.AreEqual(original.Status, page.Ticket.Status);
            CollectionAssert.AreEqual(
                Ticket.GetAllowedTransitions(original.Status).ToArray(), page.AllowedTransitions.ToArray());
            Assert.IsFalse(page.TempData.ContainsKey("SuccessMessage"));
        }

        AssertUnchanged(original, await LoadTicketAsync(id));
    }

    [TestMethod]
    [DataRow(TicketStatus.Open)]
    [DataRow(TicketStatus.InProgress)]
    [DataRow(TicketStatus.Resolved)]
    public async Task ClosedTicket_CannotBeReopenedOrChanged(TicketStatus to)
    {
        var original = await LoadTicketAsync(10);

        await using (var db = NewDbContext())
        {
            var page = NewPage(db, to);

            Assert.IsInstanceOfType<PageResult>(await page.OnPostAsync(10));
            Assert.AreEqual("This ticket is closed, so its status cannot be changed.", page.StatusError);
            Assert.IsTrue(page.IsClosed);
            Assert.IsEmpty(page.AllowedTransitions);
        }

        AssertUnchanged(original, await LoadTicketAsync(10));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(4)]
    [DataRow(7)]
    [DataRow(10)]
    public async Task SameStatus_IsNoOp_AndDoesNotChangeUpdatedAt(int id)
    {
        var original = await LoadTicketAsync(id);

        await using (var db = NewDbContext())
        {
            var page = NewPage(db, original.Status);

            var result = await page.OnPostAsync(id);

            var redirect = Assert.IsInstanceOfType<RedirectToPageResult>(result);
            Assert.AreEqual(id, redirect.RouteValues!["id"]);
            Assert.AreEqual(
                $"The ticket is already {TicketDisplay.Name(original.Status)}. No changes were made.",
                page.TempData["InfoMessage"]);
            Assert.IsFalse(page.TempData.ContainsKey("SuccessMessage"));
        }

        AssertUnchanged(original, await LoadTicketAsync(id));
    }

    [TestMethod]
    [DataRow(null)]                     // nothing selected / field removed
    [DataRow((TicketStatus)99)]         // undefined numeric value
    public async Task MissingOrUndefinedStatus_ShowsValidationMessage_AndLeavesTicketUnchanged(TicketStatus? to)
    {
        var original = await LoadTicketAsync(1);

        await using (var db = NewDbContext())
        {
            var page = NewPage(db, to);

            Assert.IsInstanceOfType<PageResult>(await page.OnPostAsync(1));
            Assert.AreEqual("Please select a valid new status.", page.StatusError);
        }

        AssertUnchanged(original, await LoadTicketAsync(1));
    }

    [TestMethod]
    public async Task UnparseableStatus_ReplacesBindingErrorWithFriendlyMessage()
    {
        var original = await LoadTicketAsync(1);

        await using (var db = NewDbContext())
        {
            // What model binding reports for a tampered value such as NewStatus=Bogus.
            var page = NewPage(db, newStatus: null);
            page.ModelState.AddModelError(nameof(DetailsModel.NewStatus), "The value 'Bogus' is not valid.");

            Assert.IsInstanceOfType<PageResult>(await page.OnPostAsync(1));
            Assert.AreEqual("Please select a valid new status.", page.StatusError);
            Assert.HasCount(1, page.ModelState[nameof(DetailsModel.NewStatus)]!.Errors);
        }

        AssertUnchanged(original, await LoadTicketAsync(1));
    }

    [TestMethod]
    public async Task UnknownId_ReturnsNotFound_AndChangesNothing()
    {
        await using var db = NewDbContext();
        var before = await db.Tickets.AsNoTracking().OrderBy(t => t.Id)
            .Select(t => new { t.Id, t.Status, t.UpdatedAt }).ToListAsync();

        var result = await NewPage(db, TicketStatus.InProgress).OnPostAsync(999);

        Assert.IsInstanceOfType<NotFoundResult>(result);
        var after = await db.Tickets.AsNoTracking().OrderBy(t => t.Id)
            .Select(t => new { t.Id, t.Status, t.UpdatedAt }).ToListAsync();
        CollectionAssert.AreEqual(before, after);
    }

    [TestMethod]
    public async Task FullLifecycle_IncludingReopen_EndsClosed()
    {
        TicketStatus[] steps =
        [
            TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.InProgress,
            TicketStatus.Resolved, TicketStatus.Closed,
        ];

        foreach (var step in steps)
        {
            await using var db = NewDbContext();
            Assert.IsInstanceOfType<RedirectToPageResult>(await NewPage(db, step).OnPostAsync(2));
        }

        await using var verifyDb = NewDbContext();
        var page = NewPage(verifyDb);
        await page.OnGetAsync(2);
        Assert.AreEqual(TicketStatus.Closed, page.Ticket.Status);
        Assert.IsTrue(page.IsClosed);
    }

    [TestMethod]
    public async Task OnlyTheTargetTicketChanges()
    {
        List<Ticket> before;
        await using (var db = NewDbContext())
        {
            before = await db.Tickets.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
            await NewPage(db, TicketStatus.InProgress).OnPostAsync(1);
        }

        await using var verifyDb = NewDbContext();
        var after = await verifyDb.Tickets.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
        Assert.HasCount(12, after);
        for (var i = 1; i < before.Count; i++)
        {
            AssertUnchanged(before[i], after[i]);
        }
    }

    [TestMethod]
    public async Task TicketList_AndStatusFilters_ReflectUpdatedStatus()
    {
        await using (var db = NewDbContext())
        {
            await NewPage(db, TicketStatus.InProgress).OnPostAsync(1);
        }

        await using var listDb = NewDbContext();
        var open = new IndexModel(listDb) { Status = TicketStatus.Open };
        await open.OnGetAsync();
        var inProgress = new IndexModel(listDb) { Status = TicketStatus.InProgress };
        await inProgress.OnGetAsync();
        var all = new IndexModel(listDb);
        await all.OnGetAsync();

        CollectionAssert.AreEqual(new[] { 2, 3 }, open.Tickets.Select(t => t.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 4, 5, 6 }, inProgress.Tickets.Select(t => t.Id).ToArray());
        Assert.AreEqual(TicketStatus.InProgress, all.Tickets.Single(t => t.Id == 1).Status);
    }

    [TestMethod]
    public async Task StatusChange_PersistsAcrossRestart_WithFileDatabase()
    {
        // An isolated, throwaway database file: never the app's helpdesk.db.
        var path = Path.Combine(Path.GetTempPath(), $"helpdesk-status-test-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False").Options;
        try
        {
            await using (var db = new AppDbContext(options))
            {
                await db.Database.MigrateAsync();
                await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc);
                Assert.IsInstanceOfType<RedirectToPageResult>(await NewPage(db, TicketStatus.Resolved).OnPostAsync(5));
            }

            // "Restart": a new context, migrations and seeding run again as at startup.
            await using (var db = new AppDbContext(options))
            {
                await db.Database.MigrateAsync();
                await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc.AddDays(1));

                Assert.AreEqual(12, await db.Tickets.CountAsync());
                var ticket = await db.Tickets.AsNoTracking().SingleAsync(t => t.Id == 5);
                Assert.AreEqual(TicketStatus.Resolved, ticket.Status);
                Assert.IsGreaterThan(ticket.CreatedAt, ticket.UpdatedAt);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private AppDbContext NewDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private async Task<Ticket> LoadTicketAsync(int id)
    {
        await using var db = NewDbContext();
        return await db.Tickets.AsNoTracking().SingleAsync(t => t.Id == id);
    }

    private static DetailsModel NewPage(AppDbContext db, TicketStatus? newStatus = null) => new(db)
    {
        NewStatus = newStatus,
        TempData = new TempDataDictionary(new DefaultHttpContext(), new InMemoryTempDataProvider()),
    };

    private static void AssertOtherFieldsUnchanged(Ticket expected, Ticket actual)
    {
        Assert.AreEqual(expected.Id, actual.Id);
        Assert.AreEqual(expected.Title, actual.Title);
        Assert.AreEqual(expected.Description, actual.Description);
        Assert.AreEqual(expected.RequesterName, actual.RequesterName);
        Assert.AreEqual(expected.RequesterEmail, actual.RequesterEmail);
        Assert.AreEqual(expected.Category, actual.Category);
        Assert.AreEqual(expected.Priority, actual.Priority);
        Assert.AreEqual(expected.CreatedAt, actual.CreatedAt);
    }

    private static void AssertUnchanged(Ticket expected, Ticket actual)
    {
        AssertOtherFieldsUnchanged(expected, actual);
        Assert.AreEqual(expected.Status, actual.Status);
        Assert.AreEqual(expected.UpdatedAt, actual.UpdatedAt);
    }

    private sealed class InMemoryTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> _values = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context) => _values;

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _values = values;
    }
}
