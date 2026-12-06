using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone;

[AuthorizeRole("zone_admin", "enterprise")]
public class ImportModel : AppPageModel
{
    public ImportResultVm? Result { get; set; }

    public void OnGet() { }

    public Task<IActionResult> OnPostCustomersAsync(IFormFile file, bool preview) =>
        ImportAsync("api/Imports/customers", file, preview);

    public Task<IActionResult> OnPostMetersAsync(IFormFile file, bool preview) =>
        ImportAsync("api/Imports/meters", file, preview);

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
        if (Result != null && !Result.Preview && Result.ValidCount > 0)
        {
            Success($"{Result.ValidCount} rows imported.");
        }

        return Page();
    }
}
