using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise.Zones;

/// <summary>
/// Creates or updates a geographic/operational zone for Enterprise Admins (uses [FromRoute] id to distinguish create vs. edit).
/// </summary>
[AuthorizeRole("enterprise")]
public class EditModel : AppPageModel
{
    public bool IsNew { get; set; } = true;
    public string? Error { get; set; }
    public List<MeterVm> Meters { get; set; } = new();
    public List<UserVm> Customers { get; set; } = new();

    [BindProperty] public string Id { get; set; } = string.Empty;
    [BindProperty] public string Name { get; set; } = string.Empty;
    [BindProperty] public string? Location { get; set; }
    [BindProperty] public string? Pincode { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public string? AdminId { get; set; }
    [BindProperty] public string? AdminName { get; set; }
    [BindProperty] public double? Latitude { get; set; }
    [BindProperty] public double? Longitude { get; set; }
    [BindProperty] public string Status { get; set; } = "Active";

    /// <summary>
    /// Generates a new zone ID in create mode or loads an existing zone and its meters/customers for editing.
    /// </summary>
    public async Task OnGetAsync(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            Id = "ZN-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
            return;
        }

        await LoadAsync(id);
    }

    /// <summary>
    /// Creates a new zone or updates an existing zone based on the route <paramref name="id"/> parameter.
    /// </summary>
    public async Task<IActionResult> OnPostAsync([FromRoute] string? id)
    {
        // Bind id explicitly from the route so the form-bound Id property does not mask create vs. edit mode.
        IsNew = string.IsNullOrEmpty(id);
        if (IsNew)
        {
            var created = await Api.PostAsync<ZoneVm>("api/Zones", new ZoneVm
            {
                Id = Id,
                Name = Name,
                Location = Location,
                Pincode = Pincode,
                Description = Description,
                AdminId = AdminId,
                AdminName = AdminName,
                Latitude = Latitude,
                Longitude = Longitude,
                Status = Status,
                CreatedAt = DateTime.UtcNow
            });
            if (!created.Ok)
            {
                Error = created.Error;
                return Page();
            }

            Success("Zone created.");
            return RedirectToPage("Index");
        }

        // Reload existing zone before PUT to preserve server-managed fields like CreatedAt and TotalMeters.
        var current = await Api.GetAsync<ZoneVm>("api/Zones/" + Uri.EscapeDataString(id!));
        if (!current.Ok || current.Data == null)
        {
            Error = current.Error;
            return Page();
        }

        var zone = current.Data;
        zone.Name = Name;
        zone.Location = Location;
        zone.Pincode = Pincode;
        zone.Description = Description;
        zone.AdminId = AdminId;
        zone.AdminName = AdminName;
        zone.Latitude = Latitude;
        zone.Longitude = Longitude;
        zone.Status = Status;
        var saved = await Api.PutAsync<MessageVm>("api/Zones/" + Uri.EscapeDataString(id!), zone);
        if (!saved.Ok)
        {
            Error = saved.Error;
            return Page();
        }

        Success("Zone updated.");
        return RedirectToPage("Index");
    }

    /// <summary>
    /// Fetches zone details along with up to 20 associated meters and customers for display on the edit page.
    /// </summary>
    private async Task LoadAsync(string id)
    {
        var zone = await Api.GetAsync<ZoneVm>("api/Zones/" + Uri.EscapeDataString(id));
        if (!zone.Ok || zone.Data == null)
        {
            Error = zone.Error ?? "Zone not found.";
            return;
        }

        IsNew = false;
        Id = zone.Data.Id;
        Name = zone.Data.Name;
        Location = zone.Data.Location;
        Pincode = zone.Data.Pincode;
        Description = zone.Data.Description;
        AdminId = zone.Data.AdminId;
        AdminName = zone.Data.AdminName;
        Latitude = zone.Data.Latitude;
        Longitude = zone.Data.Longitude;
        Status = zone.Data.Status;
        var meters = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?zoneId=" + Uri.EscapeDataString(id) + "&page=1&pageSize=20");
        Meters = meters.Data?.Items ?? new();
        var users = await Api.GetAsync<PagedResult<UserVm>>("api/Users?role=end_user&zoneId=" + Uri.EscapeDataString(id) + "&page=1&pageSize=20");
        Customers = users.Data?.Items ?? new();
    }
}
