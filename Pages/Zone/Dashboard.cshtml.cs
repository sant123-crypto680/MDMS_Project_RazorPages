using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.Zone;

[AuthorizeRole("zone_admin", "enterprise")]
public class DashboardModel : AppPageModel
{
    public ZoneDashboardVm? Data { get; set; }
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";

    public async Task OnGetAsync()
    {
        if (string.IsNullOrEmpty(ZoneId) && Role == "zone_admin")
        {
            Error = "This account has no zone assigned.";
            return;
        }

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
