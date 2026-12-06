using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone.Meters;

/// <summary>
/// Lists paginated meters in a zone with status updates, bulk deactivation, and CSV export.
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class IndexModel : AppPageModel
{
    public List<MeterVm> Meters { get; set; } = new();
    public string? State { get; set; }
    public string Sort { get; set; } = "installed_desc";
    public string? Error { get; set; }
    public PagerVm Pager { get; set; } = new();

    /// <summary>
    /// Loads a paginated, sorted, and optionally status-filtered list of meters.
    /// </summary>
    public async Task OnGetAsync(string? state, string? sort, int p = 1)
    {
        State = state;
        Sort = string.IsNullOrWhiteSpace(sort) ? "installed_desc" : sort;
        await LoadAsync(p);
    }

    /// <summary>
    /// Updates a meter's status via PATCH and redirects back while preserving the current page and status filter.
    /// </summary>
    public async Task<IActionResult> OnPostStatusAsync(string id, string status, int p = 1, string? state = null)
    {
        var result = await Api.PatchAsync<MessageVm>("api/Meters/" + Uri.EscapeDataString(id) + "/status", new { status });
        if (!result.Ok) Failure(result.Error);
        else Success($"Meter {id} is now {status}.");
        return RedirectToPage(new { p, state });
    }

    /// <summary>
    /// Bulk-deactivates the selected meters and redirects back to the meter list.
    /// </summary>
    public async Task<IActionResult> OnPostBulkAsync(string[]? ids)
    {
        if (ids == null || ids.Length == 0)
        {
            Failure("Select at least one meter.");
            return RedirectToPage();
        }

        var result = await Api.PostAsync<MessageVm>("api/Meters/bulk-deactivate", new { ids });
        if (!result.Ok) Failure(result.Error);
        else Success("Selected meters were deactivated.");
        return RedirectToPage();
    }

    /// <summary>
    /// Exports meters matching the optional status filter as a CSV file download.
    /// </summary>
    public async Task<IActionResult> OnGetExportAsync(string? state)
    {
        var url = "api/Exports/meters";
        if (!string.IsNullOrWhiteSpace(state)) url += "?status=" + Uri.EscapeDataString(state);
        var file = await Api.DownloadAsync(url);
        if (!file.Ok)
        {
            Failure(file.Error);
            return RedirectToPage(new { state });
        }

        return File(file.Bytes, "text/csv", file.FileName ?? "meters.csv");
    }

    /// <summary>
    /// Queries the meters API for the requested page and populates <see cref="Pager"/>.
    /// </summary>
    private async Task LoadAsync(int p)
    {
        var url = $"api/Meters?page={p}&pageSize=10&sortBy={Uri.EscapeDataString(Sort)}";
        if (!string.IsNullOrWhiteSpace(State)) url += "&status=" + Uri.EscapeDataString(State);
        var result = await Api.GetAsync<PagedResult<MeterVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Meters = result.Data.Items;
        // Keep active sort and status query parameters intact across page transitions.
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/Zone/Meters",
            ExtraQuery = "sort=" + Uri.EscapeDataString(Sort) + (string.IsNullOrEmpty(State) ? "" : "&state=" + Uri.EscapeDataString(State))
        };
    }
}
