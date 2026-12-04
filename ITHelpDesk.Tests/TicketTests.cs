using ITHelpDesk.Models;

namespace ITHelpDesk.Tests;

[TestClass]
public sealed class TicketTests
{
    private static readonly DateTime CreatedUtc = new(2026, 12, 1, 9, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime LaterUtc = new(2026, 12, 2, 15, 45, 0, DateTimeKind.Utc);

    // ---- Creation defaults ----

    [TestMethod]
    public void Create_SetsStatusToOpen()
    {
        var ticket = NewTicket();

        Assert.AreEqual(TicketStatus.Open, ticket.Status);
    }

    [TestMethod]
    public void Create_SetsCreatedAtAndUpdatedAtToSuppliedUtcTime()
    {
        var ticket = NewTicket();

        Assert.AreEqual(CreatedUtc, ticket.CreatedAt);
        Assert.AreEqual(CreatedUtc, ticket.UpdatedAt);
        Assert.AreEqual(DateTimeKind.Utc, ticket.CreatedAt.Kind);
    }

    [TestMethod]
    public void Create_AssignsRequesterFields()
    {
        var ticket = Ticket.Create(
            "Printer offline",
            "The printer shows as offline.\nRestarting did not help.",
            "Jordan Lee",
            "jordan.lee@example.com",
            TicketCategory.Hardware,
            TicketPriority.High,
            CreatedUtc);

        Assert.AreEqual("Printer offline", ticket.Title);
        Assert.AreEqual("The printer shows as offline.\nRestarting did not help.", ticket.Description);
        Assert.AreEqual("Jordan Lee", ticket.RequesterName);
        Assert.AreEqual("jordan.lee@example.com", ticket.RequesterEmail);
        Assert.AreEqual(TicketCategory.Hardware, ticket.Category);
        Assert.AreEqual(TicketPriority.High, ticket.Priority);
        Assert.AreEqual(0, ticket.Id);
    }

    [TestMethod]
    public void SystemSetFields_CannotBeSetFromOutsideTheEntity()
    {
        foreach (var name in new[] { nameof(Ticket.Id), nameof(Ticket.Status), nameof(Ticket.CreatedAt), nameof(Ticket.UpdatedAt) })
        {
            var setter = typeof(Ticket).GetProperty(name)!.SetMethod;
            Assert.IsTrue(setter is null || !setter.IsPublic, $"{name} must not have a public setter.");
        }
    }

    // ---- Valid transitions ----

    [TestMethod]
    [DataRow(TicketStatus.Open, TicketStatus.InProgress)]
    [DataRow(TicketStatus.InProgress, TicketStatus.Resolved)]
    [DataRow(TicketStatus.Resolved, TicketStatus.Closed)]
    [DataRow(TicketStatus.Resolved, TicketStatus.InProgress)]
    public void ChangeStatus_AllowedTransition_UpdatesStatusAndUpdatedAt(TicketStatus from, TicketStatus to)
    {
        var ticket = NewTicketWithStatus(from);

        ticket.ChangeStatus(to, LaterUtc);

        Assert.AreEqual(to, ticket.Status);
        Assert.AreEqual(LaterUtc, ticket.UpdatedAt);
        Assert.AreEqual(CreatedUtc, ticket.CreatedAt);
    }

    // ---- Invalid transitions ----

    [TestMethod]
    [DataRow(TicketStatus.Open, TicketStatus.Resolved)]
    [DataRow(TicketStatus.Open, TicketStatus.Closed)]
    [DataRow(TicketStatus.InProgress, TicketStatus.Open)]
    [DataRow(TicketStatus.InProgress, TicketStatus.Closed)]
    [DataRow(TicketStatus.Resolved, TicketStatus.Open)]
    [DataRow(TicketStatus.Closed, TicketStatus.Open)]
    [DataRow(TicketStatus.Closed, TicketStatus.InProgress)]
    [DataRow(TicketStatus.Closed, TicketStatus.Resolved)]
    public void ChangeStatus_DisallowedTransition_ThrowsAndLeavesTicketUnchanged(TicketStatus from, TicketStatus to)
    {
        var ticket = NewTicketWithStatus(from);
        var updatedAtBefore = ticket.UpdatedAt;

        Assert.ThrowsExactly<InvalidOperationException>(() => ticket.ChangeStatus(to, LaterUtc));

        Assert.AreEqual(from, ticket.Status);
        Assert.AreEqual(updatedAtBefore, ticket.UpdatedAt);
    }

    // ---- Same-status no-op ----

    [TestMethod]
    [DataRow(TicketStatus.Open)]
    [DataRow(TicketStatus.InProgress)]
    [DataRow(TicketStatus.Resolved)]
    [DataRow(TicketStatus.Closed)]
    public void ChangeStatus_SameStatus_IsNoOpAndLeavesUpdatedAtUnchanged(TicketStatus status)
    {
        var ticket = NewTicketWithStatus(status);
        var updatedAtBefore = ticket.UpdatedAt;

        ticket.ChangeStatus(status, LaterUtc);

        Assert.AreEqual(status, ticket.Status);
        Assert.AreEqual(updatedAtBefore, ticket.UpdatedAt);
    }

    // ---- Allowed transitions ----

    [TestMethod]
    [DataRow(TicketStatus.Open, new[] { TicketStatus.InProgress })]
    [DataRow(TicketStatus.InProgress, new[] { TicketStatus.Resolved })]
    [DataRow(TicketStatus.Resolved, new[] { TicketStatus.Closed, TicketStatus.InProgress })]
    [DataRow(TicketStatus.Closed, new TicketStatus[0])]
    public void GetAllowedTransitions_ReturnsExactlyTheExpectedStatuses(TicketStatus status, TicketStatus[] expected)
    {
        var actual = Ticket.GetAllowedTransitions(status);

        CollectionAssert.AreEquivalent(expected, actual.ToArray());
    }

    // ---- Helpers ----

    private static Ticket NewTicket() =>
        Ticket.Create(
            "Cannot connect to Wi-Fi",
            "My laptop cannot see the office network.",
            "Alex Morgan",
            "alex.morgan@example.com",
            TicketCategory.Network,
            TicketPriority.Medium,
            CreatedUtc);

    /// <summary>Creates a ticket and moves it to <paramref name="status"/> through allowed transitions.</summary>
    private static Ticket NewTicketWithStatus(TicketStatus status)
    {
        var ticket = NewTicket();
        var path = status switch
        {
            TicketStatus.Open => [],
            TicketStatus.InProgress => [TicketStatus.InProgress],
            TicketStatus.Resolved => [TicketStatus.InProgress, TicketStatus.Resolved],
            TicketStatus.Closed => new[] { TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed },
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };

        foreach (var step in path)
        {
            ticket.ChangeStatus(step, CreatedUtc);
        }

        return ticket;
    }
}
