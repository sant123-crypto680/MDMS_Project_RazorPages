using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise;

/// <summary>
/// Displays paginated audit logs for Enterprise Admins and supports CSV export.
/// </summary>
[AuthorizeRole("enterprise")]
public class AuditLogsModel : AppPageModel
{
    public List<AuditLogVm> Logs { get; set; } = new();
    public string? Action { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }
    public PagerVm Pager { get; set; } = new();

    /// <summary>
    /// Loads paginated audit log entries filtered by action and status.
    /// </summary>
    public async Task OnGetAsync(string? action, string? state, int p = 1)
    {
        Action = action;
        State = state;
        var url = $"api/AuditLogs?page={p}&pageSize=15";
        if (!string.IsNullOrWhiteSpace(action)) url += "&action=" + Uri.EscapeDataString(action);
        if (!string.IsNullOrWhiteSpace(state)) url += "&status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<PagedResult<AuditLogVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Logs = result.Data.Items;
        // Preserve active action and status filters across pagination links.
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/Enterprise/AuditLogs",
            ExtraQuery = (string.IsNullOrEmpty(action) ? "" : "action=" + Uri.EscapeDataString(action)) +
                         (string.IsNullOrEmpty(state) ? "" : "&state=" + Uri.EscapeDataString(state))
        };
    }

    /// <summary>
    /// Downloads all audit logs as a CSV file, or redirects with an error banner on failure.
    /// </summary>
    public async Task<IActionResult> OnGetExportAsync()
    {
        var file = await Api.DownloadAsync("api/Reports/audit-logs");
        if (!file.Ok)
        {
            Failure(file.Error);
            return RedirectToPage();
        }

        return File(file.Bytes, "text/csv", file.FileName ?? "audit_logs.csv");
    }
}
