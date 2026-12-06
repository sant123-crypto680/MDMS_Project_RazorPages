using System.Text.Json;
using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using MDMS_Project_RazorPages.Services;

namespace MDMS_Project_RazorPages.Pages.Enterprise;

/// <summary>
/// Loads geographic zone coordinates and metrics for the enterprise map view.
/// </summary>
[AuthorizeRole("enterprise")]
public class MapModel : AppPageModel
{
    public string MapJson { get; set; } = "[]";
    public string? Error { get; set; }

    /// <summary>
    /// Fetches zone map markers and serializes them to camelCase JSON for the client map view.
    /// </summary>
    public async Task OnGetAsync()
    {
        var result = await Api.GetAsync<List<MapZoneVm>>("api/Dashboard/enterprise-map");
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        MapJson = JsonSerializer.Serialize(result.Data ?? new(), MdmsApi.JsonOpts);
    }
}
