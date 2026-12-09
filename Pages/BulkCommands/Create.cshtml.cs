using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages.BulkCommands;

[AuthorizeRole("zone_admin", "enterprise")]
public class CreateModel : PageModel
{
    public IActionResult OnGet() => Redirect("/Zone/Operations#commands");
}
