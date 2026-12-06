using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.ViewComponents;

/// <summary>
/// View component that fetches and displays the current user's unread notification count.
/// </summary>
public class UnreadViewComponent : ViewComponent
{
    private readonly MdmsApi _api;

    /// <summary>
    /// Initializes the view component with the MDMS API client.
    /// </summary>
    public UnreadViewComponent(MdmsApi api)
    {
        _api = api;
    }

    /// <summary>
    /// Queries unread notifications for the signed-in user and passes the count to the view.
    /// </summary>
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = 0;
        try
        {
            var userId = HttpContext.Session.GetString(SessionKeys.UserId);
            if (!string.IsNullOrEmpty(userId))
            {
                var result = await _api.GetAsync<List<NotificationVm>>(
                    "api/Notifications?userId=" + Uri.EscapeDataString(userId) + "&isRead=false");
                count = result.Data?.Count ?? 0;
            }
        }
        catch
        {
            // Degrade gracefully to 0 so a transient API failure does not break layout rendering.
            count = 0;
        }

        return View(count);
    }
}
