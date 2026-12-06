using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.Zone;

/// <summary>
/// Loads the zone-level dashboard KPIs and consumption trend chart.
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class DashboardModel : AppPageModel
{
    public ZoneDashboardVm? Data { get; set; }
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";

    /// <summary>
    /// Loads zone KPIs and consumption trend data for the user's assigned zone (defaulting to <c>ZN-001</c> for enterprise admins).
    /// </summary>
    public async Task OnGetAsync()
    {
        if (string.IsNullOrEmpty(ZoneId) && Role == "zone_admin")
        {
            Error = "This account has no zone assigned.";
            return;
        }

        // Enterprise admins may have no ZoneId in session; default to ZN-001 when previewing the zone dashboard.
        var id = string.IsNullOrEmpty(ZoneId) ? "ZN-001" : ZoneId;
        var result = await Api.GetAsync<ZoneDashboardVm>("api/Dashboard/zone/" + Uri.EscapeDataString(id));
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Data = result.Data;
        var graph = Data?.ConsumptionTrend;
        if (graph != null && graph.Labels.Count > 0)
        {
            ChartJson = Ui.Chart(new
            {
                type = "line",
                data = new
                {
                    labels = graph.Labels,
                    datasets = new object[]
                    {
                        new { label = "kWh", data = graph.Current, borderColor = "#4f46e5", tension = 0.3 }
                    }
                },
                options = new { responsive = true }
            });
        }
    }
}
