using ITHelpDesk.Data;
using ITHelpDesk.Models;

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
}
