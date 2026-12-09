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
    public List<UserVm> AvailableZoneAdmins { get; set; } = new();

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
            await LoadAvailableZoneAdminsAsync();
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
        await LoadAvailableZoneAdminsAsync(id);
        var selectedAdmin = AvailableZoneAdmins.FirstOrDefault(user => user.Id == AdminId);
        if (selectedAdmin == null)
        {
            Error = "Choose an active, unassigned Zone Admin from the list. Create one first under Users & roles if the list is empty.";
            return Page();
        }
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
                AdminName = selectedAdmin.Name,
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
        zone.AdminName = selectedAdmin.Name;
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
        await LoadAvailableZoneAdminsAsync(id);
        var meters = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?zoneId=" + Uri.EscapeDataString(id) + "&page=1&pageSize=20");
        Meters = meters.Data?.Items ?? new();
        var users = await Api.GetAsync<PagedResult<UserVm>>("api/Users?role=end_user&zoneId=" + Uri.EscapeDataString(id) + "&page=1&pageSize=20");
        Customers = users.Data?.Items ?? new();
    }

    private async Task LoadAvailableZoneAdminsAsync(string? currentZoneId = null)
    {
        const int pageSize = 100;
        var admins = new List<UserVm>();
        var page = 1;
        int totalPages;
        do
        {
            var usersResult = await Api.GetAsync<PagedResult<UserVm>>(
                $"api/Users?role=zone_admin&page={page}&pageSize={pageSize}&sortBy=name_asc");
            if (!usersResult.Ok || usersResult.Data == null)
            {
                AvailableZoneAdmins = new();
                Error = usersResult.Error ?? "Could not load Zone Admins.";
                return;
            }

            admins.AddRange(usersResult.Data.Items);
            totalPages = usersResult.Data.TotalPages;
            page++;
        } while (page <= totalPages);

        var zonesResult = await Api.GetAsync<List<ZoneVm>>("api/Zones");
        var assignedIds = (zonesResult.Data ?? new())
            .Where(zone => !string.IsNullOrWhiteSpace(zone.AdminId) && zone.Id != currentZoneId)
            .Select(zone => zone.AdminId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        AvailableZoneAdmins = admins
            .Where(user => string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
                && !assignedIds.Contains(user.Id))
            .OrderBy(user => user.Name)
            .ToList();
        if (!string.IsNullOrWhiteSpace(currentZoneId) && !string.IsNullOrWhiteSpace(AdminId)
            && AvailableZoneAdmins.All(user => user.Id != AdminId))
        {
            var assignedUser = admins.FirstOrDefault(user => user.Id == AdminId);
            if (assignedUser != null && string.Equals(assignedUser.Status, "Active", StringComparison.OrdinalIgnoreCase))
                AvailableZoneAdmins.Add(assignedUser);
        }
    }
}
