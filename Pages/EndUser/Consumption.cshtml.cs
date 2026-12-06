using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.EndUser;

/// <summary>
/// Displays consumption charts and meter reading history for an end user's meters.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class ConsumptionModel : AppPageModel
{
    public string Range { get; set; } = "month";
    public List<MeterVm> Meters { get; set; } = new();
    public string? MeterId { get; set; }
    public ConsumptionSeriesVm? Series { get; set; }
    public List<MeterReadingVm> Readings { get; set; } = new();
    public string? Error { get; set; }
    public string ChartJson { get; set; } = "";

    /// <summary>
    /// Loads the user's meters, period-over-period consumption chart series, and recent readings for the selected meter.
    /// </summary>
    public async Task OnGetAsync(string? range, string? meterId)
    {
        Range = string.IsNullOrWhiteSpace(range) ? "month" : range;
        var meters = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?page=1&pageSize=50");
        Meters = meters.Data?.Items ?? new();
        // Default to the first available meter when no meterId is supplied in the query string.
        MeterId = string.IsNullOrWhiteSpace(meterId) ? Meters.FirstOrDefault()?.Id : meterId;

        var series = await Api.GetAsync<List<ConsumptionSeriesVm>>(
            "api/ConsumptionSeries?scope=user&scopeId=" + Uri.EscapeDataString(UserId) + "&range=" + Uri.EscapeDataString(Range));
        if (!series.Ok)
        {
            Error = series.Error;
            return;
        }

        Series = series.Data?.FirstOrDefault();
        if (Series != null && Series.Labels.Count > 0)
        {
            ChartJson = Ui.Chart(new
            {
                type = "line",
                data = new
                {
                    labels = Series.Labels,
                    datasets = new object[]
                    {
                        new { label = "Current", data = Series.Current, borderColor = "#4f46e5", tension = 0.3 },
                        new { label = "Previous", data = Series.Previous, borderColor = "#94a3b8", tension = 0.3 }
                    }
                },
                options = new { responsive = true, plugins = new { legend = new { position = "bottom" } } }
            });
        }

        if (!string.IsNullOrEmpty(MeterId))
        {
            var readings = await Api.GetAsync<PagedResult<MeterReadingVm>>(
                "api/MeterReadings?meterId=" + Uri.EscapeDataString(MeterId) + "&page=1&pageSize=30");
            Readings = readings.Data?.Items ?? new();
        }
    }
}
