using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

[TestClass]
public sealed class SeedDataTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void CreateDemoTickets_ReturnsTwelveTickets()
    {
        Assert.HasCount(12, SeedData.CreateDemoTickets(NowUtc));
    }

    [TestMethod]
    public void CreateDemoTickets_CoversEveryCategoryPriorityAndStatus()
    {
        var tickets = SeedData.CreateDemoTickets(NowUtc);

        CollectionAssert.AreEquivalent(Enum.GetValues<TicketCategory>(), tickets.Select(t => t.Category).Distinct().ToArray());
        CollectionAssert.AreEquivalent(Enum.GetValues<TicketPriority>(), tickets.Select(t => t.Priority).Distinct().ToArray());
        CollectionAssert.AreEquivalent(Enum.GetValues<TicketStatus>(), tickets.Select(t => t.Status).Distinct().ToArray());
    }

    [TestMethod]
    public void CreateDemoTickets_UsesFictionalExampleEmailsAndPastUtcTimestamps()
    {
        foreach (var ticket in SeedData.CreateDemoTickets(NowUtc))
        {
            StringAssert.EndsWith(ticket.RequesterEmail, "@example.com");
            Assert.IsLessThanOrEqualTo(NowUtc, ticket.UpdatedAt);
            Assert.IsGreaterThanOrEqualTo(ticket.CreatedAt, ticket.UpdatedAt);
        }
    }

    // ---- The seeder against a database (BR-9) ----

    [TestMethod]
    public async Task SeedDemoTickets_EmptyDatabase_InsertsTwelve_AndRunningAgainDoesNotDuplicate()
    {
        await using var connection = await OpenMigratedDatabaseAsync();

        await using (var db = NewDbContext(connection))
        {
            await SeedData.SeedDemoTicketsAsync(db, NowUtc);
        }

        await using (var db = NewDbContext(connection))
        {
            await SeedData.SeedDemoTicketsAsync(db, NowUtc.AddDays(1));
            Assert.AreEqual(12, await db.Tickets.CountAsync());
        }
    }

    [TestMethod]
    public async Task SeedDemoTickets_WhenAnyTicketExists_InsertsNothingAndLeavesItUnchanged()
    {
        await using var connection = await OpenMigratedDatabaseAsync();
        var existing = Ticket.Create("Only ticket", "Submitted before seeding.", "Jordan Lee", "jordan.lee@example.com",
            TicketCategory.Other, TicketPriority.Low, NowUtc.AddDays(-3));

        await using (var db = NewDbContext(connection))
        {
            db.Tickets.Add(existing);
            await db.SaveChangesAsync();
        }

        await using (var db = NewDbContext(connection))
        {
            await SeedData.SeedDemoTicketsAsync(db, NowUtc);
        }

        await using (var db = NewDbContext(connection))
        {
            var ticket = await db.Tickets.AsNoTracking().SingleAsync();
            Assert.AreEqual("Only ticket", ticket.Title);
            Assert.AreEqual(TicketStatus.Open, ticket.Status);
            Assert.AreEqual(NowUtc.AddDays(-3), ticket.CreatedAt);
            Assert.AreEqual(NowUtc.AddDays(-3), ticket.UpdatedAt);
        }
    }

    // The in-memory database lives as long as the returned connection stays open.
    private static async Task<SqliteConnection> OpenMigratedDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = NewDbContext(connection);
        await db.Database.MigrateAsync();
        return connection;
    }

    private static AppDbContext NewDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
}
