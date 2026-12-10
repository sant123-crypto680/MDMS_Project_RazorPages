using System.ComponentModel.DataAnnotations;
using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone.Customers;

/// <summary>
/// Creates or updates an end-user customer within a zone (uses [FromRoute] id to distinguish create vs. edit).
/// </summary>
[AuthorizeRole("zone_admin", "enterprise")]
public class EditModel : AppPageModel
{
    public bool IsNew { get; set; } = true;
    public string? Error { get; set; }
    public List<MeterVm> Meters { get; set; } = new();

    [BindProperty] public string Id { get; set; } = string.Empty;
    [BindProperty] public string Name { get; set; } = string.Empty;
    [BindProperty] public string Email { get; set; } = string.Empty;
    [BindProperty, RegularExpression("^[0-9]{0,10}$", ErrorMessage = "Phone number must contain digits only and be no longer than 10 digits.")]
    public string? Phone { get; set; }
    [BindProperty] public string? Address { get; set; }
    [BindProperty] public string Status { get; set; } = "Active";

    /// <summary>
    /// Generates a new customer ID in create mode or loads an existing customer and their meters for editing.
    /// </summary>
    public async Task OnGetAsync(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            IsNew = true;
            Id = "USR-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            return;
        }

        await LoadAsync(id);
    }

    /// <summary>
    /// Creates a new end-user customer or updates an existing customer based on the route <paramref name="id"/>.
    /// </summary>
    public async Task<IActionResult> OnPostAsync([FromRoute] string? id)
    {
        // Bind id from the route so the form-bound Id field does not conflate create and edit requests.
        IsNew = string.IsNullOrEmpty(id);
        if (!ModelState.IsValid)
            return Page();
        var zoneId = string.IsNullOrEmpty(ZoneId) ? null : ZoneId;
        if (IsNew)
        {
            var created = await Api.PostAsync<UserVm>("api/Users", new UserVm
            {
                Id = Id,
                Role = "end_user",
                ZoneId = zoneId,
                ZoneName = ZoneName,
                Name = Name,
                Email = Email,
                Phone = Phone,
                Address = Address,
                Status = Status,
                JoinedOn = DateTime.UtcNow
            });
            if (!created.Ok)
            {
                Error = created.Error;
                return Page();
            }

            Success("Customer created. Default password is 12345.");
            return RedirectToPage("Index");
        }

        // Reload existing customer before PUT to preserve fields not edited on this form (e.g., Role, ZoneId, JoinedOn).
        var current = await Api.GetAsync<UserVm>("api/Users/" + Uri.EscapeDataString(id!));
        if (!current.Ok || current.Data == null)
        {
            Error = current.Error;
            return Page();
        }

        var user = current.Data;
        user.Name = Name;
        user.Email = Email;
        user.Phone = Phone;
        user.Address = Address;
        user.Status = Status;
        var saved = await Api.PutAsync<MessageVm>("api/Users/" + Uri.EscapeDataString(id!), user);
        if (!saved.Ok)
        {
            Error = saved.Error;
            // Re-populate the assigned meters table when re-rendering the edit form on validation/API error.
            Meters = await LoadMetersAsync(id!);
            return Page();
        }

        Success("Customer updated.");
        return RedirectToPage("Index");
    }

    /// <summary>
    /// Loads the customer record and their assigned meters into page properties.
    /// </summary>
    private async Task LoadAsync(string id)
    {
        var user = await Api.GetAsync<UserVm>("api/Users/" + Uri.EscapeDataString(id));
        if (!user.Ok || user.Data == null)
        {
            Error = user.Error ?? "Customer not found.";
            IsNew = true;
            return;
        }

        IsNew = false;
        Id = user.Data.Id;
        Name = user.Data.Name;
        Email = user.Data.Email;
        Phone = user.Data.Phone;
        Address = user.Data.Address;
        Status = user.Data.Status;
        Meters = await LoadMetersAsync(id);
    }

    /// <summary>
    /// Fetches up to 20 meters owned by the specified customer.
    /// </summary>
    private async Task<List<MeterVm>> LoadMetersAsync(string ownerId)
    {
        var meters = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?ownerId=" + Uri.EscapeDataString(ownerId) + "&page=1&pageSize=20");
        return meters.Data?.Items ?? new();
    }
}
