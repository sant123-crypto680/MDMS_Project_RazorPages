using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace MDMS_Project_RazorPages.Pages.EndUser.Bills;

/// <summary>
/// Displays daily breakdown details for a specific bill and supports PDF invoice download.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class DetailsModel : AppPageModel
{
    public BillVm? Bill { get; set; }
    public List<BillDayVm> Days { get; set; } = new();
    public List<PaymentTransactionVm> PaymentAttempts { get; set; } = new();
    public PaymentTransactionVm? PaymentResult { get; set; }
    public string? Error { get; set; }

    [BindProperty]
    public string PaymentMethod { get; set; } = "UPI";

    [BindProperty]
    public bool SimulateFailure { get; set; }

    /// <summary>
    /// Fetches a bill and its daily usage breakdown after verifying end-user ownership.
    /// </summary>
    public async Task OnGetAsync(string id)
    {
        if (TempData.TryGetValue("PaymentResult", out var rawPayment) && rawPayment is string paymentJson)
        {
            try { PaymentResult = JsonSerializer.Deserialize<PaymentTransactionVm>(paymentJson, MdmsApi.JsonOpts); }
            catch (JsonException) { PaymentResult = null; }
        }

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
        if (Role == "end_user")
        {
            var payments = await FeatureApi<PaymentApiClient>().GetHistoryAsync(id);
            PaymentAttempts = payments.Data ?? new();
        }
    }

    /// <summary>Records a simulated bill payment without collecting payment credentials.</summary>
    public async Task<IActionResult> OnPostPayAsync(string id)
    {
        if (PaymentMethod is not ("UPI" or "Card" or "NetBanking"))
        {
            Failure("Choose a supported payment method.");
            return RedirectToPage(new { id });
        }

        var result = await FeatureApi<PaymentApiClient>().PayAsync(id, PaymentMethod, !SimulateFailure);
        if (result.Status == StatusCodes.Status409Conflict)
            Failure("This bill has already been paid. Its current status has been refreshed.");
        else if (!result.Ok || result.Data == null)
            Failure(result.Error);
        else
            TempData["PaymentResult"] = JsonSerializer.Serialize(result.Data, MdmsApi.JsonOpts);
        return RedirectToPage(new { id });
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
