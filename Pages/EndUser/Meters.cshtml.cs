using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;

namespace MDMS_Project_RazorPages.Pages.EndUser;

/// <summary>
/// Lists the smart meters assigned to the current end user.
/// </summary>
[AuthorizeRole("end_user", "zone_admin", "enterprise")]
public class MetersModel : AppPageModel
{
    public List<MeterVm> Meters { get; set; } = new();
    public string? Error { get; set; }

    /// <summary>
    /// Retrieves the meters visible to the signed-in user sorted newest-installed first.
    /// </summary>
    public async Task OnGetAsync()
    {
        var result = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?page=1&pageSize=50&sortBy=installed_desc");
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Meters = result.Data?.Items ?? new();
    }
}
