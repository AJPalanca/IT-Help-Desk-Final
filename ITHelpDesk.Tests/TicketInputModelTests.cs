using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Models;
using ITHelpDesk.Pages.Tickets;

namespace ITHelpDesk.Tests;

[TestClass]
public sealed class TicketInputModelTests
{
    [TestMethod]
    public void NewInput_DefaultsPriorityToMediumAndHasNoCategory()
    {
        var input = new TicketInputModel();

        Assert.AreEqual(TicketPriority.Medium, input.Priority);
        Assert.IsNull(input.Category);
    }

    [TestMethod]
    public void ValidInput_HasNoErrors()
    {
        Assert.IsEmpty(Validate(ValidInput()));
    }

    [TestMethod]
    public void MissingCategory_IsInvalid()
    {
        var input = ValidInput();
        input.Category = null;

        AssertInvalid(input, nameof(TicketInputModel.Category));
    }

    [TestMethod]
    public void MissingPriority_IsInvalid()
    {
        var input = ValidInput();
        input.Priority = null;

        AssertInvalid(input, nameof(TicketInputModel.Priority));
    }

    [TestMethod]
    [DataRow(nameof(TicketInputModel.Title), "")]
    [DataRow(nameof(TicketInputModel.Title), "   ")]
    [DataRow(nameof(TicketInputModel.Description), "")]
    [DataRow(nameof(TicketInputModel.RequesterName), "")]
    [DataRow(nameof(TicketInputModel.RequesterEmail), "")]
    public void BlankRequiredText_IsInvalid(string field, string value)
    {
        var input = ValidInput();
        SetText(input, field, value);

        AssertInvalid(input, field);
    }

    [TestMethod]
    [DataRow(nameof(TicketInputModel.Title), Ticket.TitleMaxLength)]
    [DataRow(nameof(TicketInputModel.Description), Ticket.DescriptionMaxLength)]
    [DataRow(nameof(TicketInputModel.RequesterName), Ticket.RequesterNameMaxLength)]
    public void TextAtMaxLength_IsValid_AndOneOverIsInvalid(string field, int maxLength)
    {
        var input = ValidInput();

        SetText(input, field, new string('a', maxLength));
        Assert.IsEmpty(Validate(input));

        SetText(input, field, new string('a', maxLength + 1));
        AssertInvalid(input, field);
    }

    [TestMethod]
    public void EmailAtMaxLength_IsValid_AndOneOverIsInvalid()
    {
        const string domain = "@example.com";
        var input = ValidInput();

        input.RequesterEmail = new string('a', Ticket.RequesterEmailMaxLength - domain.Length) + domain;
        Assert.IsEmpty(Validate(input));

        input.RequesterEmail = new string('a', Ticket.RequesterEmailMaxLength - domain.Length + 1) + domain;
        AssertInvalid(input, nameof(TicketInputModel.RequesterEmail));
    }

    [TestMethod]
    [DataRow("not-an-email")]
    [DataRow("missing-domain@")]
    [DataRow("@missing-user.com")]
    public void InvalidEmail_IsInvalid(string email)
    {
        var input = ValidInput();
        input.RequesterEmail = email;

        AssertInvalid(input, nameof(TicketInputModel.RequesterEmail));
    }

    internal static TicketInputModel ValidInput() => new()
    {
        Title = "Monitor flickers",
        Description = "My external monitor flickers every few seconds.\nIt started today.",
        RequesterName = "Jordan Lee",
        RequesterEmail = "jordan.lee@example.com",
        Category = TicketCategory.Hardware,
        Priority = TicketPriority.Medium,
    };

    internal static List<ValidationResult> Validate(TicketInputModel input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }

    private static void AssertInvalid(TicketInputModel input, string field)
    {
        var results = Validate(input);
        Assert.IsTrue(
            results.Any(r => r.MemberNames.Contains(field)),
            $"Expected a validation error for {field}.");
    }

    private static void SetText(TicketInputModel input, string field, string value)
    {
        typeof(TicketInputModel).GetProperty(field)!.SetValue(input, value);
    }
}
