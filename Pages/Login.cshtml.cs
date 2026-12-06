using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages;

public class LoginModel : PageModel
{
    private readonly MdmsApi _api;

    public LoginModel(MdmsApi api)
    {
        _api = api;
    }

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    public string? Error { get; set; }

    public IActionResult OnGet()
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString(SessionKeys.AccessToken)))
        {
            return RedirectToPage("/Index");
        }

        return Page();
    }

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
