using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise;

/// <summary>
/// Views and updates global enterprise configuration settings.
/// </summary>
[AuthorizeRole("enterprise")]
public class SettingsModel : AppPageModel
{
    [BindProperty]
    public EnterpriseSettingsVm? Settings { get; set; }

    public string? Error { get; set; }

    /// <summary>
    /// Loads the current global enterprise settings from the API.
    /// </summary>
    public async Task OnGetAsync()
    {
        var result = await Api.GetAsync<EnterpriseSettingsVm>("api/EnterpriseSettings");
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Settings = result.Data;
    }

    /// <summary>
    /// Saves updated enterprise settings via PUT and redirects on success.
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        if (Settings == null || string.IsNullOrEmpty(Settings.Id))
        {
            Failure("Settings could not be saved.");
            return RedirectToPage();
        }

        var result = await Api.PutAsync<MessageVm>("api/EnterpriseSettings/" + Uri.EscapeDataString(Settings.Id), Settings);
        if (!result.Ok)
        {
            Error = result.Error;
            return Page();
        }

        Success("Enterprise settings saved.");
        return RedirectToPage();
    }
}
