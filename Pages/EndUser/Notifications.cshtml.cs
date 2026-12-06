using MDMS_Project_RazorPages.Models;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.EndUser;

/// <summary>
/// Displays user notifications and supports marking individual or all items as read.
/// </summary>
public class NotificationsModel : AppPageModel
{
    public List<NotificationVm> Items { get; set; } = new();
    public string Filter { get; set; } = "all";
    public string? Error { get; set; }

    /// <summary>
    /// Loads all or unread-only notifications based on the query filter.
    /// </summary>
    public async Task OnGetAsync(string? filter)
    {
        // Restrict filter values to "unread" or "all".
        Filter = filter == "unread" ? "unread" : "all";
        await LoadAsync();
    }

    /// <summary>
    /// Marks a single notification as read via PATCH and redirects back to the list.
    /// </summary>
    public async Task<IActionResult> OnPostReadAsync(string id)
    {
        var result = await Api.PatchAsync<MessageVm>("api/Notifications/" + Uri.EscapeDataString(id) + "/read", new { });
        if (!result.Ok) Failure(result.Error);
        return RedirectToPage();
    }

    /// <summary>
    /// Marks all notifications for the current user as read and redirects back to the list.
    /// </summary>
    public async Task<IActionResult> OnPostReadAllAsync()
    {
        var result = await Api.PostAsync<MessageVm>("api/Notifications/read-all", new { });
        if (!result.Ok) Failure(result.Error);
        else Success("All notifications marked read.");
        return RedirectToPage();
    }

    /// <summary>
    /// Fetches notifications for the current session user, optionally filtering to unread items.
    /// </summary>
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
