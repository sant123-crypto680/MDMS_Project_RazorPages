using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages.Billing;

[AuthorizeRole("zone_admin", "enterprise")]
public class GenerateModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Zone/Billing");
}
