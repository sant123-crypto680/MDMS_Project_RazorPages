using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone;

[AuthorizeRole("zone_admin", "enterprise")]
public class OperationsModel : AppPageModel
{
    public List<MeterVm> Meters { get; set; } = new();
    public string? Error { get; set; }

    public async Task OnGetAsync()
    {
        var meters = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?status=Active&page=1&pageSize=100&sortBy=installed_desc");
        if (meters.Ok && meters.Data != null) Meters = meters.Data.Items;
        else Error = meters.Error;
    }

    public async Task<IActionResult> OnPostCommandAsync(string? type, string[]? meterIds)
    {
        if (meterIds == null || meterIds.Length == 0)
        {
            Failure("Select at least one active meter.");
            return RedirectToPage();
        }
        if (type is not ("Ping" or "LatestReading"))
        {
            Failure("Choose a supported meter command.");
            return RedirectToPage();
        }
        var result = await FeatureApi<MeterCommandApiClient>().CreateAsync(type, meterIds);
        if (!result.Ok || result.Data == null)
        {
            Failure(result.Error);
            return RedirectToPage();
        }
        return RedirectToPage("/Zone/CommandStatus", new { id = result.Data.RequestId });
    }

}
