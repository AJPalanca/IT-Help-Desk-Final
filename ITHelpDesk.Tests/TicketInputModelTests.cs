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

    // ---- Description line breaks (browser counts "\n", but submits "\r\n") ----

    [TestMethod]
    public void Description_CrlfLineBreaks_AreNormalizedToLf()
    {
        var input = ValidInput();
        input.Description = "Line one\r\nLine two\r\n\r\nLine four";

        Assert.AreEqual("Line one\nLine two\n\nLine four", input.Description);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(9)]
    [DataRow(500)]
    public void Description_AtMaxLengthAsCountedByBrowser_WithCrlfLineBreaks_IsValid(int lineBreaks)
    {
        var input = ValidInput();
        input.Description = BrowserSubmittedDescription(Ticket.DescriptionMaxLength, lineBreaks);

        Assert.AreEqual(Ticket.DescriptionMaxLength, input.Description.Length);
        Assert.IsEmpty(Validate(input));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(9)]
    [DataRow(500)]
    public void Description_OneOverMaxLengthAsCountedByBrowser_WithCrlfLineBreaks_IsInvalid(int lineBreaks)
    {
        var input = ValidInput();
        input.Description = BrowserSubmittedDescription(Ticket.DescriptionMaxLength + 1, lineBreaks);

        AssertInvalid(input, nameof(TicketInputModel.Description));
    }

    [TestMethod]
    public void Description_OnlyLineBreaks_IsInvalid()
    {
        var input = ValidInput();
        input.Description = "\r\n\r\n";

        AssertInvalid(input, nameof(TicketInputModel.Description));
    }

    [TestMethod]
    public void Description_Null_AsBoundFromAnEmptyField_IsInvalid()
    {
        var input = ValidInput();
        input.Description = null!;

        AssertInvalid(input, nameof(TicketInputModel.Description));
    }

    // ---- Overposting ----

    [TestMethod]
    public void InputModel_ExposesOnlyRequesterEnteredFields()
    {
        var properties = typeof(TicketInputModel).GetProperties().Select(p => p.Name).ToArray();

        CollectionAssert.AreEquivalent(
            new[]
            {
                nameof(TicketInputModel.Title), nameof(TicketInputModel.Description),
                nameof(TicketInputModel.RequesterName), nameof(TicketInputModel.RequesterEmail),
                nameof(TicketInputModel.Category), nameof(TicketInputModel.Priority),
            },
            properties);
    }

    /// <summary>
    /// A description as a browser submits it: <paramref name="browserLength"/> characters when each
    /// line break counts as one (the client-side check), sent with "\r\n" line breaks.
    /// </summary>
    internal static string BrowserSubmittedDescription(int browserLength, int lineBreaks) =>
        string.Concat(Enumerable.Repeat("a\r\n", lineBreaks)) + new string('a', browserLength - 2 * lineBreaks);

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
