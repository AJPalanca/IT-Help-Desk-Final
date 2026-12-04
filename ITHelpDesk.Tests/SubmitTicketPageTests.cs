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
/// Exercises the Submit Ticket and Ticket Details PageModels against a real
/// (in-memory) SQLite database with the app's migrations applied.
/// </summary>
[TestClass]
public sealed class SubmitTicketPageTests
{
    private static readonly DateTime SeedNowUtc = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    private SqliteConnection _connection = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        // The in-memory database lives as long as this connection stays open.
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        await using var db = NewDbContext();
        await db.Database.MigrateAsync();
        await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc);
    }

    [TestCleanup]
    public void Cleanup() => _connection.Dispose();

    [TestMethod]
    public async Task ValidSubmission_SavesOpenTicketWithUtcTimestamps()
    {
        var before = DateTime.UtcNow;
        var input = TicketInputModelTests.ValidInput();
        input.Category = TicketCategory.AccountAccess;
        input.Priority = TicketPriority.High;

        await using (var db = NewDbContext())
        {
            await NewCreatePage(db, input).OnPostAsync();
        }

        var after = DateTime.UtcNow;

        await using var verifyDb = NewDbContext();
        var saved = await verifyDb.Tickets.OrderByDescending(t => t.Id).FirstAsync();

        Assert.AreEqual(13, saved.Id);
        Assert.AreEqual(input.Title, saved.Title);
        Assert.AreEqual(input.Description, saved.Description);
        Assert.AreEqual(input.RequesterName, saved.RequesterName);
        Assert.AreEqual(input.RequesterEmail, saved.RequesterEmail);
        Assert.AreEqual(TicketCategory.AccountAccess, saved.Category);
        Assert.AreEqual(TicketPriority.High, saved.Priority);
        Assert.AreEqual(TicketStatus.Open, saved.Status);
        Assert.AreEqual(DateTimeKind.Utc, saved.CreatedAt.Kind);
        Assert.AreEqual(saved.CreatedAt, saved.UpdatedAt);
        Assert.IsTrue(saved.CreatedAt >= before && saved.CreatedAt <= after, "CreatedAt should be the submission time.");
    }

    [TestMethod]
    public async Task ValidSubmission_RedirectsToDetailsWithSuccessMessage()
    {
        await using var db = NewDbContext();
        var page = NewCreatePage(db, TicketInputModelTests.ValidInput());

        var result = await page.OnPostAsync();

        var redirect = Assert.IsInstanceOfType<RedirectToPageResult>(result);
        Assert.AreEqual("Details", redirect.PageName);
        Assert.AreEqual(13, redirect.RouteValues!["id"]);
        Assert.AreEqual(
            "Ticket #13 submitted successfully. Keep this number to track your request.",
            page.TempData["SuccessMessage"]);
    }

    [TestMethod]
    public async Task ValidSubmission_TrimsSurroundingWhitespace()
    {
        var input = TicketInputModelTests.ValidInput();
        input.Title = "  Monitor flickers  ";
        input.RequesterEmail = " jordan.lee@example.com ";

        await using (var db = NewDbContext())
        {
            await NewCreatePage(db, input).OnPostAsync();
        }

        await using var verifyDb = NewDbContext();
        var saved = await verifyDb.Tickets.SingleAsync(t => t.Id == 13);
        Assert.AreEqual("Monitor flickers", saved.Title);
        Assert.AreEqual("jordan.lee@example.com", saved.RequesterEmail);
    }

    [TestMethod]
    public async Task InvalidSubmission_RedisplaysFormWithInputAndCreatesNoTicket()
    {
        var input = TicketInputModelTests.ValidInput();
        input.Category = null;

        await using (var db = NewDbContext())
        {
            var page = NewCreatePage(db, input);
            page.ModelState.AddModelError("Input.Category", "Please select a category.");

            var result = await page.OnPostAsync();

            Assert.IsInstanceOfType<PageResult>(result);
            Assert.AreSame(input, page.Input);
        }

        await using var verifyDb = NewDbContext();
        Assert.AreEqual(12, await verifyDb.Tickets.CountAsync());
    }

    [TestMethod]
    public async Task ValidSubmission_LeavesDemoTicketsUnchanged()
    {
        List<Ticket> demoBefore;
        await using (var db = NewDbContext())
        {
            demoBefore = await db.Tickets.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
            await NewCreatePage(db, TicketInputModelTests.ValidInput()).OnPostAsync();
        }

        await using var verifyDb = NewDbContext();
        var demoAfter = await verifyDb.Tickets.AsNoTracking().Where(t => t.Id <= 12).OrderBy(t => t.Id).ToListAsync();

        Assert.HasCount(12, demoAfter);
        for (var i = 0; i < demoBefore.Count; i++)
        {
            Assert.AreEqual(demoBefore[i].Title, demoAfter[i].Title);
            Assert.AreEqual(demoBefore[i].Status, demoAfter[i].Status);
            Assert.AreEqual(demoBefore[i].CreatedAt, demoAfter[i].CreatedAt);
            Assert.AreEqual(demoBefore[i].UpdatedAt, demoAfter[i].UpdatedAt);
        }
    }

    [TestMethod]
    public async Task ValidSubmission_CrlfDescriptionAtBrowserLimit_IsSavedWithLfLineBreaks()
    {
        var input = TicketInputModelTests.ValidInput();
        input.Description = TicketInputModelTests.BrowserSubmittedDescription(Ticket.DescriptionMaxLength, lineBreaks: 9);
        Assert.IsEmpty(TicketInputModelTests.Validate(input));

        await using (var db = NewDbContext())
        {
            Assert.IsInstanceOfType<RedirectToPageResult>(await NewCreatePage(db, input).OnPostAsync());
        }

        await using var verifyDb = NewDbContext();
        var saved = await verifyDb.Tickets.SingleAsync(t => t.Id == 13);
        Assert.AreEqual(Ticket.DescriptionMaxLength, saved.Description.Length);
        Assert.DoesNotContain("\r", saved.Description);
        Assert.AreEqual(9, saved.Description.Count(c => c == '\n'));
    }

    [TestMethod]
    public async Task SubmittedTicket_PersistsAcrossRestart_WithFileDatabase()
    {
        // An isolated, throwaway database file: never the app's helpdesk.db.
        var path = Path.Combine(Path.GetTempPath(), $"helpdesk-submit-test-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False").Options;
        var input = TicketInputModelTests.ValidInput();
        try
        {
            await using (var db = new AppDbContext(options))
            {
                await db.Database.MigrateAsync();
                await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc);
                Assert.IsInstanceOfType<RedirectToPageResult>(await NewCreatePage(db, input).OnPostAsync());
            }

            // "Restart": a new context, then migrations and seeding run again as at startup.
            await using (var db = new AppDbContext(options))
            {
                await db.Database.MigrateAsync();
                await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc.AddDays(1));

                Assert.AreEqual(13, await db.Tickets.CountAsync());
                var saved = await db.Tickets.AsNoTracking().SingleAsync(t => t.Id == 13);
                Assert.AreEqual(input.Title, saved.Title);
                Assert.AreEqual(input.Description, saved.Description);
                Assert.AreEqual(input.RequesterEmail, saved.RequesterEmail);
                Assert.AreEqual(TicketStatus.Open, saved.Status);
                Assert.AreEqual(DateTimeKind.Utc, saved.CreatedAt.Kind);
                Assert.AreEqual(saved.CreatedAt, saved.UpdatedAt);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public async Task Details_RepeatedGets_DoNotCreateTickets()
    {
        await using var db = NewDbContext();
        await NewCreatePage(db, TicketInputModelTests.ValidInput()).OnPostAsync();

        var details = new DetailsModel(db);
        Assert.IsInstanceOfType<PageResult>(await details.OnGetAsync(13));
        Assert.IsInstanceOfType<PageResult>(await details.OnGetAsync(13));

        Assert.AreEqual(13, await db.Tickets.CountAsync());
        Assert.AreEqual("Monitor flickers", details.Ticket.Title);
    }

    [TestMethod]
    public async Task Details_UnknownId_ReturnsNotFound()
    {
        await using var db = NewDbContext();

        var result = await new DetailsModel(db).OnGetAsync(999);

        Assert.IsInstanceOfType<NotFoundResult>(result);
    }

    private AppDbContext NewDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private static CreateModel NewCreatePage(AppDbContext db, TicketInputModel input) => new(db)
    {
        Input = input,
        TempData = new TempDataDictionary(new DefaultHttpContext(), new InMemoryTempDataProvider()),
    };

    private sealed class InMemoryTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> _values = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context) => _values;

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _values = values;
    }
}
