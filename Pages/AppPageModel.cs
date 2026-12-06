using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages;

public class AppPageModel : PageModel
{
    protected MdmsApi Api => HttpContext.RequestServices.GetRequiredService<MdmsApi>();

    public string Role => HttpContext.Session.GetString(SessionKeys.Role) ?? string.Empty;
    public string UserId => HttpContext.Session.GetString(SessionKeys.UserId) ?? string.Empty;
    public string ZoneId => HttpContext.Session.GetString(SessionKeys.ZoneId) ?? string.Empty;
    public string ZoneName => HttpContext.Session.GetString(SessionKeys.ZoneName) ?? string.Empty;
    public string DisplayName => HttpContext.Session.GetString(SessionKeys.Name) ?? string.Empty;

    protected void Success(string message) => TempData["Success"] = message;
    protected void Failure(string? message) => TempData["Error"] = message ?? "The request could not be completed.";

    protected IActionResult Home() => Role switch
    {
        "enterprise" => RedirectToPage("/Enterprise/Dashboard"),
        "zone_admin" => RedirectToPage("/Zone/Dashboard"),
        _ => RedirectToPage("/EndUser/Dashboard")
    };
}
