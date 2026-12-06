using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise.Users;

/// <summary>
/// Lists, filters, and manages user accounts and status statistics for Enterprise Admins.
/// </summary>
[AuthorizeRole("enterprise")]
public class IndexModel : AppPageModel
{
    public List<UserVm> Users { get; set; } = new();
    public List<ZoneVm> Zones { get; set; } = new();
    public string? Query { get; set; }
    public string? RoleFilter { get; set; }
    public string? ZoneFilter { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";
    public string CurrentUserId => UserId;
    public PagerVm Pager { get; set; } = new();

    /// <summary>
    /// Loads zones, user status statistics for the doughnut chart, and paginated filtered user accounts.
    /// </summary>
    public async Task OnGetAsync(string? q, string? role, string? zoneId, string? state, int p = 1)
    {
        Query = q;
        RoleFilter = role;
        ZoneFilter = zoneId;
        State = state;
        var zones = await Api.GetAsync<List<ZoneVm>>("api/Zones");
        Zones = zones.Data ?? new();
        var stats = await Api.GetAsync<List<UserStatusStatVm>>("api/UserStatusStats");
        if (stats.Ok && stats.Data != null && stats.Data.Count > 0)
        {
            ChartJson = Ui.Chart(new
            {
                type = "doughnut",
                data = new
                {
                    labels = stats.Data.Select(s => s.Group + " " + s.Year).ToList(),
                    datasets = new object[]
                    {
                        new
                        {
                            data = stats.Data.Select(s => s.ActiveCount).ToList(),
                            backgroundColor = new[] { "#4f46e5", "#0ea5e9", "#10b981", "#f59e0b" }
                        }
                    }
                },
                options = new { responsive = true, plugins = new { legend = new { position = "bottom" } } }
            });
        }

        var url = $"api/Users?page={p}&pageSize=10&sortBy=name_asc";
        if (!string.IsNullOrWhiteSpace(q)) url += "&search=" + Uri.EscapeDataString(q);
        if (!string.IsNullOrWhiteSpace(role)) url += "&role=" + Uri.EscapeDataString(role);
        if (!string.IsNullOrWhiteSpace(zoneId)) url += "&zoneId=" + Uri.EscapeDataString(zoneId);
        if (!string.IsNullOrWhiteSpace(state)) url += "&status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<PagedResult<UserVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Users = result.Data.Items;
        // Preserve non-empty filter parameters in pagination links.
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/Enterprise/Users",
            ExtraQuery = string.Join("&", new[]
            {
                string.IsNullOrEmpty(q) ? null : "q=" + Uri.EscapeDataString(q),
                string.IsNullOrEmpty(role) ? null : "role=" + Uri.EscapeDataString(role),
                string.IsNullOrEmpty(zoneId) ? null : "zoneId=" + Uri.EscapeDataString(zoneId),
                string.IsNullOrEmpty(state) ? null : "state=" + Uri.EscapeDataString(state)
            }.Where(x => x != null))
        };
    }

    /// <summary>
    /// Bulk-deactivates the selected user accounts and redirects back to the user list.
    /// </summary>
    public async Task<IActionResult> OnPostBulkAsync(string[]? ids)
    {
        if (ids == null || ids.Length == 0)
        {
            Failure("Select at least one user.");
            return RedirectToPage();
        }

        var result = await Api.PostAsync<MessageVm>("api/Users/bulk-deactivate", new { ids });
        if (!result.Ok) Failure(result.Error);
        else Success("Selected accounts were deactivated.");
        return RedirectToPage();
    }
}
