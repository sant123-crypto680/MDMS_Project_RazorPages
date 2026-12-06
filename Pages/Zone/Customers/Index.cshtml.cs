using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone.Customers;

/// <summary>
/// Lists paginated customers in a zone and supports single or bulk status updates.
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class IndexModel : AppPageModel
{
    public List<UserVm> Customers { get; set; } = new();
    public string? Query { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }
    public PagerVm Pager { get; set; } = new();

    /// <summary>
    /// Loads a paginated list of end-user customers filtered by search query and status.
    /// </summary>
    public async Task OnGetAsync(string? q, string? state, int p = 1)
    {
        Query = q;
        State = state;
        var url = $"api/Users?role=end_user&page={p}&pageSize=10&sortBy=name_asc";
        if (!string.IsNullOrWhiteSpace(q)) url += "&search=" + Uri.EscapeDataString(q);
        if (!string.IsNullOrWhiteSpace(state)) url += "&status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<PagedResult<UserVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Customers = result.Data.Items;
        // Preserve active search and status filters across pagination links.
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/Zone/Customers",
            ExtraQuery = (string.IsNullOrEmpty(q) ? "" : "q=" + Uri.EscapeDataString(q)) +
                         (string.IsNullOrEmpty(state) ? "" : "&state=" + Uri.EscapeDataString(state))
        };
    }

    /// <summary>
    /// Updates a single customer's status via PATCH and redirects back to the customer list.
    /// </summary>
    public async Task<IActionResult> OnPostStatusAsync(string id, string status)
    {
        var result = await Api.PatchAsync<MessageVm>("api/Users/" + Uri.EscapeDataString(id) + "/status", new { status });
        if (!result.Ok) Failure(result.Error);
        else Success($"Customer {id} is now {status}.");
        return RedirectToPage();
    }

    /// <summary>
    /// Bulk-deactivates the selected customers and redirects back to the list.
    /// </summary>
    public async Task<IActionResult> OnPostBulkAsync(string[]? ids)
    {
        if (ids == null || ids.Length == 0)
        {
            Failure("Select at least one customer.");
            return RedirectToPage();
        }

        var result = await Api.PostAsync<MessageVm>("api/Users/bulk-deactivate", new { ids });
        if (!result.Ok) Failure(result.Error);
        else Success("Selected customers were deactivated.");
        return RedirectToPage();
    }
}
