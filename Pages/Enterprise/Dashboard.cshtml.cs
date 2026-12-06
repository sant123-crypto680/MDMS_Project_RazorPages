using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.Enterprise;

/// <summary>
/// Loads the enterprise-wide KPI dashboard and zone consumption bar chart.
/// </summary>
[AuthorizeRole("enterprise")]
public class DashboardModel : AppPageModel
{
    public EnterpriseDashboardVm? Data { get; set; }
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";

    /// <summary>
    /// Fetches enterprise-wide KPIs and zone performance data, serializing consumption totals into a bar chart.
    /// </summary>
    public async Task OnGetAsync()
    {
        var result = await Api.GetAsync<EnterpriseDashboardVm>("api/Dashboard/enterprise");
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Data = result.Data;
        var zones = Data?.ZoneWisePerformance ?? new();
        if (zones.Count > 0)
        {
            ChartJson = Ui.Chart(new
            {
                type = "bar",
                data = new
                {
                    labels = zones.Select(z => z.ZoneName).ToList(),
                    datasets = new object[]
                    {
                        new { label = "kWh", data = zones.Select(z => z.ConsumptionKwh).ToList(), backgroundColor = "#4f46e5" }
                    }
                },
                options = new { responsive = true, plugins = new { legend = new { display = false } } }
            });
        }
    }
}
