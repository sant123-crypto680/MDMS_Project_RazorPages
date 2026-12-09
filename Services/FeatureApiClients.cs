using MDMS_Project_RazorPages.Models;

namespace MDMS_Project_RazorPages.Services;

/// <summary>Typed command endpoints, sharing the session-aware MDMS HTTP transport.</summary>
public sealed class MeterCommandApiClient(MdmsApi api)
{
    public Task<ApiCall<BulkCommandSummaryVm>> CreateAsync(string type, string[] meterIds) =>
        api.PostAsync<BulkCommandSummaryVm>("api/meter-commands/bulk", new { type, meterIds });

    public Task<ApiCall<BulkCommandSummaryVm>> GetRequestAsync(string id) =>
        api.GetAsync<BulkCommandSummaryVm>("api/meter-commands/" + Uri.EscapeDataString(id));

    public Task<ApiCall<List<MeterCommandVm>>> GetCommandsAsync(string id) =>
        api.GetAsync<List<MeterCommandVm>>("api/meter-commands/" + Uri.EscapeDataString(id) + "/commands");
}

/// <summary>Typed billing endpoints, sharing the session-aware MDMS HTTP transport.</summary>
public sealed class BillingApiClient(MdmsApi api)
{
    public Task<ApiCall<BillVm>> GenerateAsync(string meterId, string billingMonth) =>
        api.PostAsync<BillVm>("api/billing/generate", new { meterId, billingMonth });

    public Task<ApiCall<PagedResult<BillVm>>> GetRecentAsync(int page, int pageSize) =>
        api.GetAsync<PagedResult<BillVm>>($"api/Bills?page={page}&pageSize={pageSize}&sortBy=date_desc");
}

/// <summary>Typed bill payment endpoints, sharing the session-aware MDMS HTTP transport.</summary>
public sealed class PaymentApiClient(MdmsApi api)
{
    public Task<ApiCall<PaymentTransactionVm>> PayAsync(string billId, string method, bool simulateSuccess) =>
        api.PostAsync<PaymentTransactionVm>($"api/bills/{Uri.EscapeDataString(billId)}/payments/mock", new { method, simulateSuccess });

    public Task<ApiCall<List<PaymentTransactionVm>>> GetHistoryAsync(string billId) =>
        api.GetAsync<List<PaymentTransactionVm>>($"api/bills/{Uri.EscapeDataString(billId)}/payments");
}

/// <summary>Typed alert endpoints, sharing the session-aware MDMS HTTP transport.</summary>
public sealed class AlertApiClient(MdmsApi api)
{
    public Task<ApiCall<List<AlertVm>>> GetAlertsAsync(string? severity, string? status)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(severity)) query.Add("severity=" + Uri.EscapeDataString(severity));
        if (!string.IsNullOrWhiteSpace(status)) query.Add("status=" + Uri.EscapeDataString(status));
        var url = "api/Alerts" + (query.Count == 0 ? string.Empty : "?" + string.Join("&", query));
        return api.GetAsync<List<AlertVm>>(url);
    }

    public Task<ApiCall<AlertVm>> UpdateStatusAsync(string id, string status) =>
        api.PatchAsync<AlertVm>("api/Alerts/" + Uri.EscapeDataString(id) + "/status", new { status });
}
