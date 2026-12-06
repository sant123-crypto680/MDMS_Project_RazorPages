using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone;

/// <summary>
/// Handles bulk CSV import and validation previews for customers and meters within a zone.
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class ImportModel : AppPageModel
{
    public ImportResultVm? Result { get; set; }

    /// <summary>
    /// Renders the CSV bulk import form.
    /// </summary>
    public void OnGet() { }

    /// <summary>
    /// Uploads a customer CSV file for validation preview or live import.
    /// </summary>
    public Task<IActionResult> OnPostCustomersAsync(IFormFile file, bool preview) =>
        ImportAsync("api/Imports/customers", file, preview);

    /// <summary>
    /// Uploads a meter CSV file for validation preview or live import.
    /// </summary>
    public Task<IActionResult> OnPostMetersAsync(IFormFile file, bool preview) =>
        ImportAsync("api/Imports/meters", file, preview);

    /// <summary>
    /// Validates the uploaded CSV file and posts it to the specified import endpoint.
    /// </summary>
    private async Task<IActionResult> ImportAsync(string url, IFormFile file, bool preview)
    {
        if (file == null || file.Length == 0)
        {
            Failure("Choose a CSV file.");
            return Page();
        }

        var result = await Api.ImportAsync(url, file, preview);
        if (!result.Ok)
        {
            Failure(result.Error);
            return Page();
        }

        Result = result.Data;
        // Only display an imported-rows banner when committing (not during dry-run preview).
        if (Result != null && !Result.Preview && Result.ValidCount > 0)
        {
            Success($"{Result.ValidCount} rows imported.");
        }

        return Page();
    }
}
