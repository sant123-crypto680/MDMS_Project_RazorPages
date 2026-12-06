using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages;

/// <summary>
/// Redirects the root landing route to the current user's role-specific dashboard.
/// </summary>
public class IndexModel : AppPageModel
{
    /// <summary>
    /// Redirects the root request to the authenticated user's role-specific home dashboard.
    /// </summary>
    public IActionResult OnGet() => Home();
}
