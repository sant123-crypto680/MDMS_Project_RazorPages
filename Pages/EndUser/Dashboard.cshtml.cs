using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.EndUser;

/// <summary>
/// Loads the end-user dashboard summary and consumption comparison chart.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class DashboardModel : AppPageModel
{
    public EndUserDashboardVm? Data { get; set; }
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";

    /// <summary>
    /// Fetches the end-user dashboard summary for the current session user and builds the usage trend chart.
    /// </summary>
    public async Task OnGetAsync()
    {
        var result = await Api.GetAsync<EndUserDashboardVm>("api/Dashboard/end-user/" + Uri.EscapeDataString(UserId));
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Data = result.Data;
        var graph = Data?.ConsumptionGraph;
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
                        new { label = "Current", data = graph.Current, borderColor = "#4f46e5", tension = 0.3 },
                        new { label = "Previous", data = graph.Previous, borderColor = "#94a3b8", tension = 0.3 }
                    }
                },
                options = new { responsive = true, plugins = new { legend = new { position = "bottom" } } }
            });
        }
    }
}
