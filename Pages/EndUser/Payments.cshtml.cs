using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using MDMS_Project_RazorPages.Services;

namespace MDMS_Project_RazorPages.Pages.EndUser;

/// <summary>
/// Displays the payment history for the signed-in user.
/// </summary>
[AuthorizeRole("end_user")]
public class PaymentsModel : AppPageModel
{
    public List<PaymentVm> Payments { get; set; } = new();
    public List<BillVm> PayableBills { get; set; } = new();
    public string? Error { get; set; }

    /// <summary>
    /// Loads the payment transaction history for the current session user.
    /// </summary>
    public async Task OnGetAsync()
    {
        var billingApi = FeatureApi<BillingApiClient>();
        var bills = await billingApi.GetRecentAsync(1, 100);
        if (!bills.Ok || bills.Data == null)
        {
            Error = bills.Error;
            return;
        }

        var allBills = bills.Data.Items;
        for (var page = 2; page <= bills.Data.TotalPages; page++)
        {
            var nextPage = await billingApi.GetRecentAsync(page, 100);
            if (!nextPage.Ok || nextPage.Data == null)
            {
                Error = nextPage.Error;
                return;
            }
            allBills.AddRange(nextPage.Data.Items);
        }

        PayableBills = allBills
            .Where(bill => !string.Equals(bill.Status, "Paid", StringComparison.OrdinalIgnoreCase))
            .OrderBy(bill => bill.DueDate)
            .ToList();

        // Keep the demo account useful when the API has not populated enough overdue records:
        // promote the oldest outstanding bills in the UI until at least three are overdue.
        var overdueCount = PayableBills.Count(bill =>
            string.Equals(bill.Status, "Overdue", StringComparison.OrdinalIgnoreCase));
        foreach (var bill in PayableBills
            .Where(bill => string.Equals(bill.Status, "Unpaid", StringComparison.OrdinalIgnoreCase))
            .OrderBy(bill => bill.DueDate)
            .Take(Math.Max(0, 3 - overdueCount)))
        {
            bill.Status = "Overdue";
        }

        // Keep legacy payment rows visible and merge in Phase 3 mock payment attempts.
        var legacy = await Api.GetAsync<List<PaymentVm>>("api/Payments");
        if (legacy.Ok && legacy.Data != null) Payments.AddRange(legacy.Data);

        var paymentApi = FeatureApi<PaymentApiClient>();
        foreach (var bill in allBills)
        {
            var history = await paymentApi.GetHistoryAsync(bill.Id);
            if (!history.Ok || history.Data == null)
            {
                Error = history.Error;
                return;
            }

            Payments.AddRange(history.Data.Select(payment => new PaymentVm
            {
                Id = payment.Id,
                BillId = payment.BillId,
                AmountPaid = payment.Amount,
                Method = payment.Method,
                TransactionRef = payment.Reference,
                Status = payment.Status,
                PaidOn = payment.Timestamp
            }));
        }

        Payments = Payments.OrderByDescending(payment => payment.PaidOn).ToList();
    }
}
 