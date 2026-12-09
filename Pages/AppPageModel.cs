using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages;

/// <summary>
/// Base Razor PageModel exposing MDMS API access, session user context, TempData alerts, and role-based home redirects.
/// </summary>
public class AppPageModel : PageModel
{
    // Resolve MdmsApi lazily from the current request scope so derived PageModels do not need boilerplate constructors.
    protected MdmsApi Api => HttpContext.RequestServices.GetRequiredService<MdmsApi>();
    protected T FeatureApi<T>() where T : notnull => HttpContext.RequestServices.GetRequiredService<T>();

    public string Role => HttpContext.Session.GetString(SessionKeys.Role) ?? string.Empty;
    public string UserId => HttpContext.Session.GetString(SessionKeys.UserId) ?? string.Empty;
    public string ZoneId => HttpContext.Session.GetString(SessionKeys.ZoneId) ?? string.Empty;
    public string ZoneName => HttpContext.Session.GetString(SessionKeys.ZoneName) ?? string.Empty;
    public string DisplayName => HttpContext.Session.GetString(SessionKeys.Name) ?? string.Empty;

    /// <summary>
    /// Stores a success banner message in <see cref="PageModel.TempData"/> for display after redirect.
    /// </summary>
    protected void Success(string message) => TempData["Success"] = message;

    /// <summary>
    /// Stores an error banner message in <see cref="PageModel.TempData"/> with a default fallback.
    /// </summary>
    protected void Failure(string? message) => TempData["Error"] = message ?? "The request could not be completed.";

    /// <summary>
    /// Redirects the current user to their role-appropriate landing dashboard.
    /// </summary>
    protected IActionResult Home() => Role switch
    {
        "enterprise" => RedirectToPage("/Enterprise/Dashboard"),
        "zone_admin" => RedirectToPage("/Zone/Dashboard"),
        _ => RedirectToPage("/EndUser/Dashboard")
    };
}
