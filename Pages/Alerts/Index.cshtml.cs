using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Alerts;

/// <summary>
/// Displays system alerts filtered by zone, severity, and status.
/// </summary>
public class IndexModel : AppPageModel
{
    public List<AlertVm> Alerts { get; set; } = new();
    public string? Severity { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }

    /// <summary>
    /// Fetches alerts filtered by severity, status, and (for non-enterprise users) the current user's zone.
    /// </summary>
    public async Task OnGetAsync(string? severity, string? state)
    {
        Severity = severity;
        State = state;
        // The API applies the caller's role and zone scope from the bearer token.
        var result = await FeatureApi<AlertApiClient>().GetAlertsAsync(severity, state);
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Alerts = result.Data ?? new();
    }

    public async Task<IActionResult> OnPostStatusAsync(string id, string status, string? severity, string? state)
    {
        if (Role == "end_user" || status is not ("Acknowledged" or "Resolved" or "Pending"))
        {
            Failure("This alert status change is not available for your account.");
            return RedirectToPage(new { severity, state });
        }
        var result = await FeatureApi<AlertApiClient>().UpdateStatusAsync(id, status);
        if (!result.Ok) Failure(result.Error);
        else Success($"Alert marked {status.ToLowerInvariant()}.");
        return RedirectToPage(new { severity, state });
    }
}
