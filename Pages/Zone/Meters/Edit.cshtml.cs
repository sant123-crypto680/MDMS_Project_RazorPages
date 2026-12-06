using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone.Meters;

/// <summary>
/// Creates or updates a smart meter assigned to a customer and zone (uses [FromRoute] id to distinguish create vs. edit).
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class EditModel : AppPageModel
{
    public bool IsNew => string.IsNullOrEmpty(ExistingId);
    public string? ExistingId { get; set; }
    public string RoleName => Role;
    public List<UserVm> Customers { get; set; } = new();
    public List<TariffVm> Tariffs { get; set; } = new();
    public List<ZoneVm> Zones { get; set; } = new();
    public string? Error { get; set; }

    [BindProperty] public string Id { get; set; } = string.Empty;
    [BindProperty] public string OwnerId { get; set; } = string.Empty;
    [BindProperty] public string TariffId { get; set; } = "TRF-RES";
    // Bind the "ZoneId" form field to ZoneIdValue so it does not collide with AppPageModel.ZoneId.
    [BindProperty(Name = "ZoneId")] public string ZoneIdValue { get; set; } = string.Empty;
    [BindProperty] public string? Address { get; set; }
    [BindProperty] public string Status { get; set; } = "Active";
    [BindProperty] public bool IsPrimary { get; set; }

    /// <summary>
    /// Loads lookup lists and either initializes a new meter ID or fetches an existing meter for editing.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(string? id)
    {
        await LoadLookupsAsync();
        if (string.IsNullOrEmpty(id))
        {
            Id = "MTR-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            ZoneIdValue = Role == "zone_admin" ? ZoneIdSession() : Zones.FirstOrDefault()?.Id ?? "";
            return Page();
        }

        var meter = await Api.GetAsync<MeterVm>("api/Meters/" + Uri.EscapeDataString(id));
        if (!meter.Ok || meter.Data == null)
        {
            Error = meter.Error ?? "Meter not found.";
            return Page();
        }

        ExistingId = id;
        Id = meter.Data.Id;
        OwnerId = meter.Data.OwnerId;
        TariffId = meter.Data.TariffId;
        ZoneIdValue = meter.Data.ZoneId;
        Address = meter.Data.Address;
        Status = meter.Data.Status;
        IsPrimary = meter.Data.IsPrimary;
        return Page();
    }

    /// <summary>
    /// Creates a new meter or updates an existing meter based on the route <paramref name="id"/>.
    /// </summary>
    public async Task<IActionResult> OnPostAsync([FromRoute] string? id)
    {
        await LoadLookupsAsync();
        // Use the route parameter rather than form-bound Id to determine create vs. edit mode.
        ExistingId = id;
        var tariff = Tariffs.FirstOrDefault(t => t.Id == TariffId);
        // Zone admins cannot reassign meters outside their own session zone.
        var zoneId = Role == "zone_admin" ? ZoneIdSession() : ZoneIdValue;
        var zoneName = Zones.FirstOrDefault(z => z.Id == zoneId)?.Name ?? ZoneName;
        var owner = Customers.FirstOrDefault(c => c.Id == OwnerId);

        if (string.IsNullOrEmpty(id))
        {
            var created = await Api.PostAsync<MeterVm>("api/Meters", new MeterVm
            {
                Id = Id,
                OwnerId = OwnerId,
                OwnerName = owner?.Name,
                ZoneId = zoneId,
                ZoneName = zoneName,
                TariffId = TariffId,
                TariffCategory = tariff?.Category,
                Address = Address,
                Status = Status,
                IsPrimary = IsPrimary,
                InstalledOn = DateTime.UtcNow
            });
            if (!created.Ok)
            {
                Error = created.Error;
                return Page();
            }

            Success("Meter created.");
            return RedirectToPage("Index");
        }

        // Reload existing meter before PUT to preserve reading telemetry fields not present on the form.
        var current = await Api.GetAsync<MeterVm>("api/Meters/" + Uri.EscapeDataString(id));
        if (!current.Ok || current.Data == null)
        {
            Error = current.Error;
            return Page();
        }

        var meter = current.Data;
        meter.OwnerId = OwnerId;
        meter.OwnerName = owner?.Name ?? meter.OwnerName;
        meter.ZoneId = zoneId;
        meter.ZoneName = zoneName;
        meter.TariffId = TariffId;
        meter.TariffCategory = tariff?.Category ?? meter.TariffCategory;
        meter.Address = Address;
        meter.Status = Status;
        meter.IsPrimary = IsPrimary;
        var saved = await Api.PutAsync<MessageVm>("api/Meters/" + Uri.EscapeDataString(id), meter);
        if (!saved.Ok)
        {
            Error = saved.Error;
            return Page();
        }

        Success("Meter updated.");
        return RedirectToPage("Index");
    }

    /// <summary>
    /// Reads the signed-in user's assigned zone ID from session.
    /// </summary>
    private string ZoneIdSession() => HttpContext.Session.GetString(Services.SessionKeys.ZoneId) ?? "";

    /// <summary>
    /// Loads customer, tariff, and (for enterprise admins) zone lookup lists for form dropdowns.
    /// </summary>
    private async Task LoadLookupsAsync()
    {
        var usersUrl = "api/Users?role=end_user&page=1&pageSize=100";
        var users = await Api.GetAsync<PagedResult<UserVm>>(usersUrl);
        Customers = users.Data?.Items ?? new();
        var tariffs = await Api.GetAsync<List<TariffVm>>("api/Tariffs");
        Tariffs = tariffs.Data ?? new();
        if (Role == "enterprise")
        {
            var zones = await Api.GetAsync<List<ZoneVm>>("api/Zones");
            Zones = zones.Data ?? new();
        }
    }
}
