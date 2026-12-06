using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Enterprise.Users;

[AuthorizeRole("enterprise")]
public class EditModel : AppPageModel
{
    public bool IsNew { get; set; } = true;
    public string? Error { get; set; }
    public List<ZoneVm> Zones { get; set; } = new();

    [BindProperty] public string Id { get; set; } = string.Empty;
    [BindProperty] public string Name { get; set; } = string.Empty;
    [BindProperty] public string Email { get; set; } = string.Empty;
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string RoleName { get; set; } = "zone_admin";
    [BindProperty] public string? ZoneIdValue { get; set; }
    [BindProperty] public string Status { get; set; } = "Active";

    public async Task OnGetAsync(string? id)
    {
        await LoadZonesAsync();
        if (string.IsNullOrEmpty(id))
        {
            Id = "USR-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            RoleName = "zone_admin";
            return;
        }

        var user = await Api.GetAsync<UserVm>("api/Users/" + Uri.EscapeDataString(id));
        if (!user.Ok || user.Data == null)
        {
            Error = user.Error ?? "User not found.";
            return;
        }

        IsNew = false;
        Id = user.Data.Id;
        Name = user.Data.Name;
        Email = user.Data.Email;
        Phone = user.Data.Phone;
        RoleName = user.Data.Role;
        ZoneIdValue = user.Data.ZoneId;
        Status = user.Data.Status;
    }

    public async Task<IActionResult> OnPostAsync(string? id)
    {
        await LoadZonesAsync();
        IsNew = string.IsNullOrEmpty(id);
        var zone = Zones.FirstOrDefault(z => z.Id == ZoneIdValue);
        if (IsNew)
        {
            var created = await Api.PostAsync<UserVm>("api/Users", new UserVm
            {
                Id = Id,
                Role = "zone_admin",
                ZoneId = string.IsNullOrEmpty(ZoneIdValue) ? null : ZoneIdValue,
                ZoneName = zone?.Name,
                Name = Name,
                Email = Email,
                Phone = Phone,
                Status = Status,
                JoinedOn = DateTime.UtcNow
            });
            if (!created.Ok)
            {
                Error = created.Error;
                return Page();
            }

            Success("Zone admin created. Default password is 12345.");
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
        user.Role = RoleName;
        user.ZoneId = string.IsNullOrEmpty(ZoneIdValue) ? null : ZoneIdValue;
        user.ZoneName = zone?.Name;
        user.Status = Status;
        var saved = await Api.PutAsync<MessageVm>("api/Users/" + Uri.EscapeDataString(id!), user);
        if (!saved.Ok)
        {
            Error = saved.Error;
            return Page();
        }

        Success("User updated.");
        return RedirectToPage("Index");
    }

    private async Task LoadZonesAsync()
    {
        var zones = await Api.GetAsync<List<ZoneVm>>("api/Zones");
        Zones = zones.Data ?? new();
    }
}
