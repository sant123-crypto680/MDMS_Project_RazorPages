using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.EndUser.Bills;

/// <summary>
/// Lists paginated bills for the current user with optional status filtering.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class IndexModel : AppPageModel
{
    public List<BillVm> Bills { get; set; } = new();
    public string? State { get; set; }
    public string? Error { get; set; }
    public PagerVm Pager { get; set; } = new();

    /// <summary>
    /// Loads a paginated list of bills for the current user and builds pagination links preserving the status filter.
    /// </summary>
    public async Task OnGetAsync(string? state, int p = 1)
    {
        State = state;
        var url = $"api/Bills?userId={Uri.EscapeDataString(UserId)}&page={p}&pageSize=10&sortBy=date_desc";
        if (!string.IsNullOrWhiteSpace(state)) url += "&status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<PagedResult<BillVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Bills = result.Data.Items;
        // Preserve the selected bill status across page navigation links.
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/EndUser/Bills",
            ExtraQuery = string.IsNullOrEmpty(state) ? "" : "state=" + Uri.EscapeDataString(state)
        };
    }
}
