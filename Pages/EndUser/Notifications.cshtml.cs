using MDMS_Project_RazorPages.Models;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.EndUser;

public class NotificationsModel : AppPageModel
{
    public List<NotificationVm> Items { get; set; } = new();
    public string Filter { get; set; } = "all";
    public string? Error { get; set; }

    public async Task OnGetAsync(string? filter)
    {
        Filter = filter == "unread" ? "unread" : "all";
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostReadAsync(string id)
    {
        var result = await Api.PatchAsync<MessageVm>("api/Notifications/" + Uri.EscapeDataString(id) + "/read", new { });
        if (!result.Ok) Failure(result.Error);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReadAllAsync()
    {
        var result = await Api.PostAsync<MessageVm>("api/Notifications/read-all", new { });
        if (!result.Ok) Failure(result.Error);
        else Success("All notifications marked read.");
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        var url = "api/Notifications?userId=" + Uri.EscapeDataString(UserId);
        if (Filter == "unread") url += "&isRead=false";
        var result = await Api.GetAsync<List<NotificationVm>>(url);
        if (!result.Ok)
        {
            Error = result.Error;
            return;
        }

        Items = result.Data ?? new();
    }
}
