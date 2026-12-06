using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Pages;

/// <summary>
/// Displays the HTTP status / not-found page for missing routes or resources.
/// </summary>
public class NotFoundModel : PageModel
{
    /// <summary>
    /// Handles re-executed HTTP error requests for the not-found/status page.
    /// </summary>
    public void OnGet(int? code) { }
}
