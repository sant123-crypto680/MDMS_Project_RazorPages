using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.EndUser;

[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class PaymentsModel : AppPageModel
{
    public List<PaymentVm> Payments { get; set; } = new();
    public string? Error { get; set; }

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
