using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.EndUser;

/// <summary>
/// Displays the payment history for the signed-in user.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class PaymentsModel : AppPageModel
{
    public List<PaymentVm> Payments { get; set; } = new();
    public string? Error { get; set; }

    /// <summary>
    /// Loads the payment transaction history for the current session user.
    /// </summary>
    public async Task OnGetAsync()
    {
        var result = await Api.GetAsync<List<PaymentVm>>("api/Payments?userId=" + Uri.EscapeDataString(UserId));
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Payments = result.Data ?? new();
    }
}
