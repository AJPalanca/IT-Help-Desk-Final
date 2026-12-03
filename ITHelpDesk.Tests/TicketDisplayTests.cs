using ITHelpDesk.Models;
using ITHelpDesk.Pages.Tickets;

namespace ITHelpDesk.Tests;

[TestClass]
public sealed class TicketDisplayTests
{
    [TestMethod]
    [DataRow(TicketStatus.Open, "Open")]
    [DataRow(TicketStatus.InProgress, "In Progress")]
    [DataRow(TicketStatus.Resolved, "Resolved")]
    [DataRow(TicketStatus.Closed, "Closed")]
    public void Name_Status_UsesDisplayName(TicketStatus status, string expected)
    {
        Assert.AreEqual(expected, TicketDisplay.Name(status));
    }

    [TestMethod]
    public void Name_Category_UsesDisplayName()
    {
        Assert.AreEqual("Account/Access", TicketDisplay.Name(TicketCategory.AccountAccess));
        Assert.AreEqual("Hardware", TicketDisplay.Name(TicketCategory.Hardware));
    }

    [TestMethod]
    [DataRow(TicketPriority.Low, "text-bg-secondary")]
    [DataRow(TicketPriority.Medium, "text-bg-warning")]
    [DataRow(TicketPriority.High, "text-bg-danger")]
    public void PriorityBadgeClass_MatchesSpecification(TicketPriority priority, string expected)
    {
        Assert.AreEqual(expected, TicketDisplay.PriorityBadgeClass(priority));
    }

    [TestMethod]
    [DataRow(TicketStatus.Open, "text-bg-primary")]
    [DataRow(TicketStatus.InProgress, "text-bg-info")]
    [DataRow(TicketStatus.Resolved, "text-bg-success")]
    [DataRow(TicketStatus.Closed, "text-bg-dark")]
    public void StatusBadgeClass_MatchesSpecification(TicketStatus status, string expected)
    {
        Assert.AreEqual(expected, TicketDisplay.StatusBadgeClass(status));
    }
}
