using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.Reports;

/// <summary>
/// Displays zone and monthly consumption reports with a bar chart summary.
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class IndexModel : AppPageModel
{
    public string RoleName => Role;
    public string? ZoneIdFilter { get; set; }
    public string? Month { get; set; }
    public List<ZoneVm> Zones { get; set; } = new();
    public List<ConsumptionReportRowVm> Rows { get; set; } = new();
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";

    /// <summary>
    /// Loads consumption report rows filtered by zone and billing month and prepares the Chart.js bar payload.
    /// </summary>
    public async Task OnGetAsync(string? zoneId, string? month)
    {
        ZoneIdFilter = zoneId;
        Month = month;
        // Only enterprise admins can filter across multiple zones.
        if (Role == "enterprise")
        {
            var zones = await Api.GetAsync<List<ZoneVm>>("api/Zones");
            Zones = zones.Data ?? new();
        }

        var url = "api/Reports/consumption?";
        if (!string.IsNullOrWhiteSpace(zoneId)) url += "zoneId=" + Uri.EscapeDataString(zoneId) + "&";
        if (!string.IsNullOrWhiteSpace(month)) url += "billingMonth=" + Uri.EscapeDataString(month);
        var result = await Api.GetAsync<List<ConsumptionReportRowVm>>(url.TrimEnd('&', '?'));
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Rows = result.Data ?? new();
        if (Rows.Count > 0)
        {
            ChartJson = Ui.Chart(new
            {
                type = "bar",
                data = new
                {
                    labels = Rows.Select(r => $"{r.ZoneId} {r.BillingMonth}").ToList(),
                    datasets = new object[]
                    {
                        new { label = "kWh", data = Rows.Select(r => r.TotalUnitsKwh).ToList(), backgroundColor = "#4f46e5" }
                    }
                },
                options = new { responsive = true, plugins = new { legend = new { display = false } } }
            });
        }
    }
}
