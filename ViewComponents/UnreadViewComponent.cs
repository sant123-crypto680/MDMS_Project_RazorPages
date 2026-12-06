using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.ViewComponents;

public class UnreadViewComponent : ViewComponent
{
    private readonly MdmsApi _api;

    public UnreadViewComponent(MdmsApi api)
    {
        _api = api;
    }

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
            count = 0;
        }

        return View(count);
    }
}
