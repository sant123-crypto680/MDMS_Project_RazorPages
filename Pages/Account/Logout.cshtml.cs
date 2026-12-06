using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Account;

public class LogoutModel : AppPageModel
{
    public async Task<IActionResult> OnPostAsync()
    {
        await Api.LogoutAsync();
        return RedirectToPage("/Login");
    }
}
