using MDMS_Project_RazorPages.Models;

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
        var url = "api/Alerts?";
        // Scope non-enterprise users to alerts in their assigned zone.
        if (Role != "enterprise" && !string.IsNullOrEmpty(ZoneId))
            url += "zoneId=" + Uri.EscapeDataString(ZoneId) + "&";
        if (!string.IsNullOrWhiteSpace(severity)) url += "severity=" + Uri.EscapeDataString(severity) + "&";
        if (!string.IsNullOrWhiteSpace(state)) url += "status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<List<AlertVm>>(url.TrimEnd('&', '?'));
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Alerts = result.Data ?? new();
    }
}
