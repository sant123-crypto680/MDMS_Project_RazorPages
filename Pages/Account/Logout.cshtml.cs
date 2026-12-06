using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Account;

/// <summary>
/// Signs the current user out of the MDMS session and redirects to the login page.
/// </summary>
public class LogoutModel : AppPageModel
{
    /// <summary>
    /// Revokes the API session, clears local session cookies/state, and redirects to <c>/Login</c>.
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        await Api.LogoutAsync();
        return RedirectToPage("/Login");
    }
}
