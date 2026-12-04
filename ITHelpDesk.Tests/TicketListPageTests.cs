using ITHelpDesk.Data;
using ITHelpDesk.Models;
using ITHelpDesk.Pages.Tickets;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

/// <summary>
/// Exercises the ticket list PageModel's search, filters, and ordering against a real
/// (in-memory) SQLite database with the app's migrations and the 12 demo tickets.
/// Demo tickets are created newest first, so the unfiltered list is #1 through #12.
/// </summary>
[TestClass]
public sealed class TicketListPageTests
{
    private static readonly DateTime SeedNowUtc = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        await _db.Database.MigrateAsync();
        await SeedData.SeedDemoTicketsAsync(_db, SeedNowUtc);
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [TestMethod]
    public async Task NoFilters_ListsAllTicketsNewestFirst()
    {
        var page = await LoadAsync();

        CollectionAssert.AreEqual(Enumerable.Range(1, 12).ToArray(), Ids(page));
        Assert.IsFalse(page.HasFilters);
    }

    [TestMethod]
    public async Task NewlySubmittedTicket_AppearsFirst()
    {
        _db.Tickets.Add(Ticket.Create("Mouse not working", "It stopped.", "Jordan Lee", "jordan.lee@example.com",
            TicketCategory.Hardware, TicketPriority.Low, SeedNowUtc.AddMinutes(1)));
        await _db.SaveChangesAsync();

        var page = await LoadAsync();

        Assert.HasCount(13, page.Tickets);
        Assert.AreEqual(13, page.Tickets[0].Id);
    }

    [TestMethod]
    [DataRow("LAPTOP", new[] { 1 })]                 // title, different case
    [DataRow("wi-fi", new[] { 7 })]                  // title, partial, different case
    [DataRow("printer", new[] { 10 })]               // title, partial
    [DataRow("lopez", new[] { 1 })]                  // requester name, different case
    [DataRow("O'CON", new[] { 6 })]                  // requester name, partial with apostrophe
    [DataRow("  outlook  ", new[] { 4 })]            // surrounding whitespace ignored
    public async Task Search_MatchesTitleOrRequesterName_CaseInsensitivePartial(string search, int[] expectedIds)
    {
        var page = await LoadAsync(search: search);

        CollectionAssert.AreEqual(expectedIds, Ids(page));
        Assert.AreEqual(search.Trim(), page.Search);
    }

    [TestMethod]
    [DataRow("Élodie")]       // "Élodie": exactly as stored, accented capital
    [DataRow("Écran")]        // "Écran": exactly as stored, in the title
    [DataRow("lodie MART")]        // ASCII letters still match in any case
    [DataRow("JOSÉ")]         // "JOSÉ": accented letter stored lower-case still matches in any case
    [DataRow("josé")]         // "josé"
    public async Task Search_NonAsciiText_MatchesWhenTypedAsStored(string search)
    {
        // SQLite's lower() only folds ASCII letters, so "É" stays "É" in the database.
        _db.Tickets.Add(Ticket.Create("Écran noir", "The screen is black.", "Élodie Martin",
            "elodie.martin@example.com", TicketCategory.Hardware, TicketPriority.Low, SeedNowUtc.AddMinutes(1)));
        _db.Tickets.Add(Ticket.Create("Clavier", "Keys stick.", "José García",
            "jose.garcia@example.com", TicketCategory.Hardware, TicketPriority.Low, SeedNowUtc.AddMinutes(2)));
        await _db.SaveChangesAsync();

        var expected = search.StartsWith("jos", StringComparison.OrdinalIgnoreCase) ? 14 : 13;

        CollectionAssert.AreEqual(new[] { expected }, Ids(await LoadAsync(search: search)));
    }

    [TestMethod]
    public async Task Search_DoesNotMatchDescriptionOrEmail()
    {
        // "charging" only appears in a description; "example.com" only in emails.
        Assert.IsEmpty((await LoadAsync(search: "charging")).Tickets);
        Assert.IsEmpty((await LoadAsync(search: "example.com")).Tickets);
    }

    [TestMethod]
    public async Task Search_TreatsSqlWildcardsLiterally()
    {
        Assert.IsEmpty((await LoadAsync(search: "%")).Tickets);
        Assert.IsEmpty((await LoadAsync(search: "_")).Tickets);
    }

    [TestMethod]
    [DataRow(TicketStatus.Open, new[] { 1, 2, 3 })]
    [DataRow(TicketStatus.InProgress, new[] { 4, 5, 6 })]
    [DataRow(TicketStatus.Resolved, new[] { 7, 8, 9 })]
    [DataRow(TicketStatus.Closed, new[] { 10, 11, 12 })]
    public async Task StatusFilter_ShowsOnlyThatStatus(TicketStatus status, int[] expectedIds)
    {
        CollectionAssert.AreEqual(expectedIds, Ids(await LoadAsync(status: status)));
    }

    [TestMethod]
    [DataRow(TicketCategory.Hardware, new[] { 1, 6, 10 })]
    [DataRow(TicketCategory.Software, new[] { 4, 8, 12 })]
    [DataRow(TicketCategory.Network, new[] { 2, 7 })]
    [DataRow(TicketCategory.AccountAccess, new[] { 5, 9 })]
    [DataRow(TicketCategory.Other, new[] { 3, 11 })]
    public async Task CategoryFilter_ShowsOnlyThatCategory(TicketCategory category, int[] expectedIds)
    {
        CollectionAssert.AreEqual(expectedIds, Ids(await LoadAsync(category: category)));
    }

    [TestMethod]
    public async Task SearchAndFilters_Combine()
    {
        CollectionAssert.AreEqual(new[] { 6 }, Ids(await LoadAsync(status: TicketStatus.InProgress, category: TicketCategory.Hardware)));
        CollectionAssert.AreEqual(new[] { 8 }, Ids(await LoadAsync(search: "excel", category: TicketCategory.Software)));
        CollectionAssert.AreEqual(new[] { 10 }, Ids(await LoadAsync(search: "e", status: TicketStatus.Closed, category: TicketCategory.Hardware)));
    }

    [TestMethod]
    public async Task NoMatches_ReturnsEmptyListWithFiltersActive()
    {
        var page = await LoadAsync(search: "laptop", status: TicketStatus.Closed);

        Assert.IsEmpty(page.Tickets);
        Assert.IsTrue(page.HasFilters);
    }

    [TestMethod]
    public async Task BlankSearchAndUndefinedEnumValues_AreIgnored()
    {
        var page = await LoadAsync(search: "   ", status: (TicketStatus)99, category: (TicketCategory)99);

        Assert.HasCount(12, page.Tickets);
        Assert.IsNull(page.Search);
        Assert.IsNull(page.Status);
        Assert.IsNull(page.Category);
        Assert.IsFalse(page.HasFilters);
    }

    [TestMethod]
    public async Task Listing_DoesNotModifyTickets()
    {
        var before = await _db.Tickets.AsNoTracking().OrderBy(t => t.Id)
            .Select(t => new { t.Id, t.Status, t.UpdatedAt }).ToListAsync();

        await LoadAsync(search: "a", status: TicketStatus.Open);

        var after = await _db.Tickets.AsNoTracking().OrderBy(t => t.Id)
            .Select(t => new { t.Id, t.Status, t.UpdatedAt }).ToListAsync();
        CollectionAssert.AreEqual(before, after);
    }

    private async Task<IndexModel> LoadAsync(string? search = null, TicketStatus? status = null, TicketCategory? category = null)
    {
        var page = new IndexModel(_db) { Search = search, Status = status, Category = category };
        await page.OnGetAsync();
        return page;
    }

    private static int[] Ids(IndexModel page) => page.Tickets.Select(t => t.Id).ToArray();
}
