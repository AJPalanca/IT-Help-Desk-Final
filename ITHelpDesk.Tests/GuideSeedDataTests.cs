using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ITHelpDesk.Tests;

/// <summary>
/// The six seeded troubleshooting guides: their content, and that the migration
/// seeds them exactly once without touching existing tickets.
/// </summary>
[TestClass]
public sealed class GuideSeedDataTests
{
    private static readonly DateTime SeedNowUtc = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void CreateGuides_ReturnsTheSixGuidesWithStableIdsAndCategories()
    {
        var guides = GuideSeedData.CreateGuides();

        var expected = new (int Id, string Title, TicketCategory Category)[]
        {
            (1, "Reset Your Password", TicketCategory.AccountAccess),
            (2, "Troubleshoot Wi-Fi Connectivity", TicketCategory.Network),
            (3, "Troubleshoot Printer Problems", TicketCategory.Hardware),
            (4, "Fix Outlook Not Opening", TicketCategory.Software),
            (5, "Troubleshoot a Slow Computer", TicketCategory.Hardware),
            (6, "Install an Application", TicketCategory.Software),
        };
        CollectionAssert.AreEqual(expected, guides.Select(g => (g.Id, g.Title, g.Category)).ToArray());
    }

    [TestMethod]
    public void CreateGuides_FieldsAreWithinLimits()
    {
        foreach (var guide in GuideSeedData.CreateGuides())
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(guide.Title), $"Guide {guide.Id} title");
            Assert.IsLessThanOrEqualTo(TroubleshootingGuide.TitleMaxLength, guide.Title.Length, $"Guide {guide.Id} title");
            Assert.IsFalse(string.IsNullOrWhiteSpace(guide.Summary), $"Guide {guide.Id} summary");
            Assert.IsLessThanOrEqualTo(TroubleshootingGuide.SummaryMaxLength, guide.Summary.Length, $"Guide {guide.Id} summary");
            Assert.IsFalse(string.IsNullOrWhiteSpace(guide.Content), $"Guide {guide.Id} content");
        }
    }

    [TestMethod]
    public void CreateGuides_ContentIsPlainTextWithNumberedStepsAndTicketGuidance()
    {
        foreach (var guide in GuideSeedData.CreateGuides())
        {
            var lines = guide.Content.Split('\n');

            // Steps are numbered 1, 2, 3, ... in order, one per line.
            var stepNumbers = lines
                .Select(line => line.Split(". ", 2)[0])
                .TakeWhile(prefix => int.TryParse(prefix, out _))
                .Select(int.Parse)
                .ToArray();
            Assert.IsGreaterThanOrEqualTo(5, stepNumbers.Length, $"Guide {guide.Id} steps");
            CollectionAssert.AreEqual(Enumerable.Range(1, stepNumbers.Length).ToArray(), stepNumbers, $"Guide {guide.Id} steps");

            CollectionAssert.Contains(lines, "When to submit a ticket:", $"Guide {guide.Id}");
            Assert.DoesNotContain("\r", guide.Content, $"Guide {guide.Id} line endings");
            Assert.DoesNotContain("<", guide.Content, $"Guide {guide.Id} must be plain text, not HTML");
        }
    }

    [TestMethod]
    public async Task Migrations_SeedExactlySixGuides_AndRunningAgainDoesNotDuplicate()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using (var db = NewDbContext(connection))
        {
            await db.Database.MigrateAsync();
        }

        // A restart runs Migrate() again on the same database.
        await using (var db = NewDbContext(connection))
        {
            await db.Database.MigrateAsync();

            var stored = await db.TroubleshootingGuides.AsNoTracking().OrderBy(g => g.Id).ToListAsync();
            var expected = GuideSeedData.CreateGuides();

            Assert.HasCount(6, stored);
            CollectionAssert.AreEqual(
                expected.Select(g => (g.Id, g.Title, g.Category, g.Summary, g.Content)).ToArray(),
                stored.Select(g => (g.Id, g.Title, g.Category, g.Summary, g.Content)).ToArray());
        }
    }

    [TestMethod]
    public async Task Migrations_StoreGuideCategoryAsReadableString()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using (var db = NewDbContext(connection))
        {
            await db.Database.MigrateAsync();
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Category FROM TroubleshootingGuides WHERE Id = 1";

        Assert.AreEqual("AccountAccess", await command.ExecuteScalarAsync());
    }

    [TestMethod]
    public async Task GuidesMigration_OnExistingDatabase_KeepsExistingTicketsUnchanged()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        // A database from before guides existed, with tickets in it.
        await using (var db = NewDbContext(connection))
        {
            await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
            await SeedData.SeedDemoTicketsAsync(db, SeedNowUtc);
        }

        var before = await ReadTicketsAsync(connection);
        Assert.HasCount(12, before);

        await using (var db = NewDbContext(connection))
        {
            await db.Database.MigrateAsync();
            await SeedData.SeedDemoTicketsAsync(db, DateTime.UtcNow);

            Assert.AreEqual(6, await db.TroubleshootingGuides.CountAsync());
        }

        CollectionAssert.AreEqual(before, await ReadTicketsAsync(connection));
    }

    private static AppDbContext NewDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

    // Reads the raw stored rows so the comparison does not depend on EF Core mapping.
    private static async Task<List<string>> ReadTicketsAsync(SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT Id, Title, Description, RequesterName, RequesterEmail, Category, Priority, Status, CreatedAt, UpdatedAt " +
            "FROM Tickets ORDER BY Id";

        var rows = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i))));
        }

        return rows;
    }
}
