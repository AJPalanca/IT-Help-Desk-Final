using ITHelpDesk.Data;
using ITHelpDesk.Models;
using ITHelpDesk.Pages.Guides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

/// <summary>
/// Exercises the guide list and guide details PageModels against a real (in-memory)
/// SQLite database with the app's migrations, which seed the six guides.
/// Guides: #1 Account/Access, #2 Network, #3 and #5 Hardware, #4 and #6 Software.
/// </summary>
[TestClass]
public sealed class GuidePageTests
{
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        await _db.Database.MigrateAsync();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [TestMethod]
    public async Task List_NoFilter_ShowsAllSixGuidesInOrder()
    {
        var page = await LoadListAsync();

        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, Ids(page));
        Assert.IsFalse(page.HasFilters);
    }

    [TestMethod]
    [DataRow(TicketCategory.AccountAccess, new[] { 1 })]
    [DataRow(TicketCategory.Network, new[] { 2 })]
    [DataRow(TicketCategory.Hardware, new[] { 3, 5 })]
    [DataRow(TicketCategory.Software, new[] { 4, 6 })]
    public async Task List_CategoryFilter_ShowsOnlyThatCategory(TicketCategory category, int[] expectedIds)
    {
        var page = await LoadListAsync(category);

        CollectionAssert.AreEqual(expectedIds, Ids(page));
        Assert.IsTrue(page.Guides.All(g => g.Category == category));
        Assert.IsTrue(page.HasFilters);
    }

    [TestMethod]
    public async Task List_CategoryWithNoGuides_ReturnsEmptyListWithFilterActive()
    {
        var page = await LoadListAsync(TicketCategory.Other);

        Assert.IsEmpty(page.Guides);
        Assert.IsTrue(page.HasFilters);
    }

    [TestMethod]
    public async Task List_UndefinedCategory_IsIgnored()
    {
        var page = await LoadListAsync((TicketCategory)99);

        Assert.HasCount(6, page.Guides);
        Assert.IsNull(page.Category);
        Assert.IsFalse(page.HasFilters);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(5)]
    [DataRow(6)]
    public async Task Details_ExistingGuide_ShowsTheWholeGuide(int id)
    {
        var expected = GuideSeedData.CreateGuides().Single(g => g.Id == id);
        var page = new DetailsModel(_db);

        Assert.IsInstanceOfType<PageResult>(await page.OnGetAsync(id));

        Assert.AreEqual(expected.Title, page.Guide.Title);
        Assert.AreEqual(expected.Category, page.Guide.Category);
        Assert.AreEqual(expected.Summary, page.Guide.Summary);
        Assert.AreEqual(expected.Content, page.Guide.Content);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    [DataRow(-1)]
    [DataRow(int.MaxValue)]
    public async Task Details_NonexistentGuide_ReturnsNotFound(int id)
    {
        var page = new DetailsModel(_db);

        Assert.IsInstanceOfType<NotFoundResult>(await page.OnGetAsync(id));
    }

    private async Task<IndexModel> LoadListAsync(TicketCategory? category = null)
    {
        var page = new IndexModel(_db) { Category = category };
        await page.OnGetAsync();
        return page;
    }

    private static int[] Ids(IndexModel page) => page.Guides.Select(g => g.Id).ToArray();
}
