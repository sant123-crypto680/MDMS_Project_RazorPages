using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.EndUser.Bills;

/// <summary>
/// Displays daily breakdown details for a specific bill and supports PDF invoice download.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class DetailsModel : AppPageModel
{
    public BillVm? Bill { get; set; }
    public List<BillDayVm> Days { get; set; } = new();
    public string? Error { get; set; }

    /// <summary>
    /// Fetches a bill and its daily usage breakdown after verifying end-user ownership.
    /// </summary>
    public async Task OnGetAsync(string id)
    {
        var bill = await Api.GetAsync<BillVm>("api/Bills/" + Uri.EscapeDataString(id));
        if (!bill.Ok || bill.Data == null)
        {
            Error = bill.Error ?? "Bill not found.";
            return;
        }

        // Prevent end users from viewing bills belonging to other customers.
        if (Role == "end_user" && bill.Data.UserId != UserId)
        {
            Error = "This bill belongs to another customer.";
            return;
        }

        Bill = bill.Data;
        var days = await Api.GetAsync<List<BillDayVm>>("api/BillDays?billId=" + Uri.EscapeDataString(id));
        Days = days.Data ?? new();
    }

    /// <summary>
    /// Streams the bill invoice as a PDF file after verifying the bill exists and is accessible to the user.
    /// </summary>
    public async Task<IActionResult> OnGetPdfAsync(string id)
    {
        var bill = await Api.GetAsync<BillVm>("api/Bills/" + Uri.EscapeDataString(id));
        if (!bill.Ok || bill.Data == null) return NotFound();
        if (Role == "end_user" && bill.Data.UserId != UserId) return Forbid();

        var file = await Api.DownloadAsync("api/Bills/" + Uri.EscapeDataString(id) + "/pdf");
        if (!file.Ok) return BadRequest(file.Error ?? "The PDF could not be downloaded.");
        return File(file.Bytes, file.ContentType, file.FileName ?? $"bill-{id}.pdf");
    }
}
