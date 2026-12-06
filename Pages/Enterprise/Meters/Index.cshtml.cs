using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise.Meters;

[AuthorizeRole("enterprise")]
public class IndexModel : AppPageModel
{
    public List<MeterVm> Meters { get; set; } = new();
    public List<ZoneVm> Zones { get; set; } = new();
    public string? ZoneFilter { get; set; }
    public string? State { get; set; }
    public string? Error { get; set; }
    public PagerVm Pager { get; set; } = new();

    public async Task OnGetAsync(string? zoneId, string? state, int p = 1)
    {
        ZoneFilter = zoneId;
        State = state;
        var zones = await Api.GetAsync<List<ZoneVm>>("api/Zones");
        Zones = zones.Data ?? new();
        var url = $"api/Meters?page={p}&pageSize=10&sortBy=installed_desc";
        if (!string.IsNullOrWhiteSpace(zoneId)) url += "&zoneId=" + Uri.EscapeDataString(zoneId);
        if (!string.IsNullOrWhiteSpace(state)) url += "&status=" + Uri.EscapeDataString(state);
        var result = await Api.GetAsync<PagedResult<MeterVm>>(url);
        if (!result.Ok || result.Data == null)
        {
            Error = result.Error;
            return;
        }

        Meters = result.Data.Items;
        Pager = new PagerVm
        {
            Page = result.Data.Page,
            TotalPages = result.Data.TotalPages,
            TotalCount = result.Data.TotalCount,
            BasePath = "/Enterprise/Meters",
            ExtraQuery = (string.IsNullOrEmpty(zoneId) ? "" : "zoneId=" + Uri.EscapeDataString(zoneId)) +
                         (string.IsNullOrEmpty(state) ? "" : "&state=" + Uri.EscapeDataString(state))
        };
    }

    public async Task<IActionResult> OnGetExportAsync(string? state, string? zoneId)
    {
        var url = "api/Exports/meters?";
        if (!string.IsNullOrWhiteSpace(state)) url += "status=" + Uri.EscapeDataString(state) + "&";
        if (!string.IsNullOrWhiteSpace(zoneId)) url += "zoneId=" + Uri.EscapeDataString(zoneId);
        var file = await Api.DownloadAsync(url.TrimEnd('&', '?'));
        if (!file.Ok)
        {
            Failure(file.Error);
            return RedirectToPage();
        }

        return File(file.Bytes, "text/csv", file.FileName ?? "meters.csv");
    }
}
