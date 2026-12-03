using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ITHelpDesk.Pages;

/// <summary>
/// Friendly page for error status codes without a body (e.g. a 404 for an unknown ticket id).
/// Reached through UseStatusCodePagesWithReExecute, which keeps the original status code.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class StatusCodeModel : PageModel
{
    public int Code { get; private set; }

    public bool IsNotFound => Code == StatusCodes.Status404NotFound;

    public void OnGet(int code) => Code = code;

    // A POST that ends in a 404 (or other status) is re-executed as a POST.
    public void OnPost(int code) => Code = code;
}
