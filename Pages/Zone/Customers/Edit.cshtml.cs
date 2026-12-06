using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone.Customers;

[AuthorizeRole("zone_admin", "enterprise")]
public class EditModel : AppPageModel
{
    public bool IsNew { get; set; } = true;
    public string? Error { get; set; }
    public List<MeterVm> Meters { get; set; } = new();

    [BindProperty] public string Id { get; set; } = string.Empty;
    [BindProperty] public string Name { get; set; } = string.Empty;
    [BindProperty] public string Email { get; set; } = string.Empty;
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string? Address { get; set; }
    [BindProperty] public string Status { get; set; } = "Active";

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

    public async Task<IActionResult> OnPostAsync([FromRoute] string? id)
    {
        IsNew = string.IsNullOrEmpty(id);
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
            Meters = await LoadMetersAsync(id!);
            return Page();
        }

        Success("Customer updated.");
        return RedirectToPage("Index");
    }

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

    private async Task<List<MeterVm>> LoadMetersAsync(string ownerId)
    {
        var meters = await Api.GetAsync<PagedResult<MeterVm>>("api/Meters?ownerId=" + Uri.EscapeDataString(ownerId) + "&page=1&pageSize=20");
        return meters.Data?.Items ?? new();
    }
}
