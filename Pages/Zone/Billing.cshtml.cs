using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone;

[AuthorizeRole("zone_admin", "enterprise")]
public class BillingModel : AppPageModel
{
    public List<MeterVm> Meters { get; set; } = new();
    public List<BillVm> Bills { get; set; } = new();
    public string BillingMonth { get; set; } = DateTime.Today.AddMonths(-1).ToString("yyyy-MM");
    public string? MeterId { get; set; }

    public async Task OnGetAsync(string? month, string? meterId)
    {
        BillingMonth = string.IsNullOrWhiteSpace(month) ? BillingMonth : month;
        MeterId = meterId;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostAsync(string? meterId, string? billingMonth)
    {
        MeterId = meterId;
        BillingMonth = billingMonth ?? BillingMonth;

        if (string.IsNullOrWhiteSpace(meterId) ||
            !System.Text.RegularExpressions.Regex.IsMatch(BillingMonth, @"^\d{4}-(0[1-9]|1[0-2])$"))
        {
            Failure("Choose a meter and billing month in YYYY-MM format.");
            await LoadAsync();
            return Page();
        }

        var result = await FeatureApi<BillingApiClient>().GenerateAsync(meterId, BillingMonth);
        if (!result.Ok)
        {
            Failure(result.Error);
            await LoadAsync();
            return Page();
        }

        Success("Bill generated successfully.");
        return RedirectToPage(new { month = BillingMonth, meterId });
    }

    private async Task LoadAsync()
    {
        var meters = await Api.GetAsync<PagedResult<MeterVm>>(
            "api/Meters?status=Active&page=1&pageSize=100&sortBy=installed_desc");
        if (meters.Ok && meters.Data != null)
            Meters = meters.Data.Items;
        else
            Failure(meters.Error);

        var bills = await FeatureApi<BillingApiClient>().GetRecentAsync(1, 30);
        if (bills.Ok && bills.Data != null)
            Bills = bills.Data.Items;
        else
            Failure(bills.Error);
    }
}
