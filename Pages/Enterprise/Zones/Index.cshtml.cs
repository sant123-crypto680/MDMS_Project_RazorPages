using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise.Zones;

/// <summary>
/// Lists paginated zones and handles zone status updates for Enterprise Admins.
/// </summary>
[AuthorizeRole("enterprise")]
public class IndexModel : AppPageModel
{
    public List<ZoneVm> Zones { get; set; } = new();
    public string? Query { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }
    public PagerVm Pager { get; set; } = new();

    /// <summary>
    /// Loads a paginated list of zones filtered by search query and status.
    /// </summary>
    public async Task OnGetAsync(string? q, string? state, int p = 1)
    {
        Query = q;
        State = state;
        var url = $"api/Zones?page={p}&pageSize=10&sortBy=name_asc";
        if (!string.IsNullOrWhiteSpace(q)) url += "&search=" + Uri.EscapeDataString(q);
        if (!string.IsNullOrWhiteSpace(state)) url += "&status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<PagedResult<ZoneVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Zones = result.Data.Items;
        // Preserve active search and status filters in pagination links.
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/Enterprise/Zones",
            ExtraQuery = (string.IsNullOrEmpty(q) ? "" : "q=" + Uri.EscapeDataString(q)) +
                         (string.IsNullOrEmpty(state) ? "" : "&state=" + Uri.EscapeDataString(state))
        };
    }

    /// <summary>
    /// Updates a zone's active/inactive status via PATCH and redirects back to the list.
    /// </summary>
    public async Task<IActionResult> OnPostStatusAsync(string id, string status)
    {
        var result = await Api.PatchAsync<MessageVm>("api/Zones/" + Uri.EscapeDataString(id) + "/status", new { status });
        if (!result.Ok) Failure(result.Error);
        else Success($"Zone {id} is now {status}.");
        return RedirectToPage();
    }
}
