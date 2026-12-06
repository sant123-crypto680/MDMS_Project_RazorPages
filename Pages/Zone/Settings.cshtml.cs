using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone;

/// <summary>
/// Views and updates zone-level configuration settings.
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class SettingsModel : AppPageModel
{
    [BindProperty]
    public ZoneSettingsVm? Settings { get; set; }

    public string? Error { get; set; }

    /// <summary>
    /// Loads threshold and notification settings for the current zone.
    /// </summary>
    public async Task OnGetAsync() => await LoadAsync();

    /// <summary>
    /// Persists updated zone alert thresholds and notification channels via PUT.
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        if (Settings == null || string.IsNullOrEmpty(Settings.Id))
        {
            Failure("Settings could not be saved.");
            return RedirectToPage();
        }

        var result = await Api.PutAsync<MessageVm>("api/ZoneSettings/" + Uri.EscapeDataString(Settings.Id), Settings);
        if (!result.Ok)
        {
            Error = result.Error;
            return Page();
        }

        Success("Zone settings saved.");
        return RedirectToPage();
    }

    /// <summary>
    /// Fetches zone settings from the API, matching the session <c>ZoneId</c> for zone admins.
    /// </summary>
    private async Task LoadAsync()
    {
        var url = "api/ZoneSettings";
        if (!string.IsNullOrEmpty(ZoneId)) url += "?zoneId=" + Uri.EscapeDataString(ZoneId);
        var result = await Api.GetAsync<List<ZoneSettingsVm>>(url);
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Settings = result.Data?.FirstOrDefault();
        // Ensure a zone_admin edits only their own zone's record even if the API returns multiple entries.
        if (Role == "zone_admin" && Settings != null && Settings.ZoneId != ZoneId)
        {
            Settings = result.Data?.FirstOrDefault(s => s.ZoneId == ZoneId);
        }
    }
}
