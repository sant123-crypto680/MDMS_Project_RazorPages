using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.EndUser.Bills;

[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class DetailsModel : AppPageModel
{
    public BillVm? Bill { get; set; }
    public List<BillDayVm> Days { get; set; } = new();
    public string? Error { get; set; }

    public async Task OnGetAsync(string id)
    {
        var bill = await Api.GetAsync<BillVm>("api/Bills/" + Uri.EscapeDataString(id));
        if (!bill.Ok || bill.Data == null)
        {
            Error = bill.Error ?? "Bill not found.";
            return;
        }

        if (Role == "end_user" && bill.Data.UserId != UserId)
        {
            Error = "This bill belongs to another customer.";
            return;
        }

        Bill = bill.Data;
        var days = await Api.GetAsync<List<BillDayVm>>("api/BillDays?billId=" + Uri.EscapeDataString(id));
        Days = days.Data ?? new();
    }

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
