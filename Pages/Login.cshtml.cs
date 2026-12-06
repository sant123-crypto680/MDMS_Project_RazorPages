using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages;

/// <summary>
/// Handles user sign-in via the MDMS API and redirects authenticated users to the dashboard.
/// </summary>
public class LoginModel : PageModel
{
    private readonly MdmsApi _api;

    /// <summary>
    /// Initializes the login page model with the MDMS API client.
    /// </summary>
    public LoginModel(MdmsApi api)
    {
        _api = api;
    }

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    public string? Error { get; set; }

    /// <summary>
    /// Renders the sign-in form or redirects already-authenticated users to the dashboard.
    /// </summary>
    public IActionResult OnGet()
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString(SessionKeys.AccessToken)))
        {
            return RedirectToPage("/Index");
        }

        return Page();
    }

    /// <summary>
    /// Submits credentials to the API, populates the session on success, and redirects to <c>/Index</c>.
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        var result = await _api.LoginAsync(Email, Password);
        if (!result.Ok || result.Data?.User == null)
        {
            Error = result.Error ?? "Sign in failed.";
            return Page();
        }

        return RedirectToPage("/Index");
    }
}
