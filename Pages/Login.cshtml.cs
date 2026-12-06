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
    public string? LoadError { get; set; }
    public List<UserVm> DemoUsers { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString(SessionKeys.AccessToken)))
        {
            return RedirectToPage("/Index");
        }

        await LoadDemoAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var result = await _api.LoginAsync(Email, Password);
        if (!result.Ok || result.Data?.User == null)
        {
            Error = result.Error ?? "Sign in failed.";
            await LoadDemoAsync();
            return Page();
        }

        return RedirectToPage("/Index");
    }

    private async Task LoadDemoAsync()
    {
        var demo = await _api.GetPublicAsync<List<UserVm>>("api/Users/demo-users");
        if (demo.Ok && demo.Data != null)
        {
            DemoUsers = demo.Data;
        }
        else
        {
            LoadError = "Demo accounts could not be loaded. Start the backend on http://localhost:5178 and refresh this page.";
        }
    }
}
