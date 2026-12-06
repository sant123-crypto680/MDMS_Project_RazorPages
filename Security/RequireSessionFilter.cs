using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Security;

public sealed class RequireSessionFilter : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
        if (IsPublic(path))
        {
            await next();
            return;
        }

        var token = context.HttpContext.Session.GetString(SessionKeys.AccessToken);
        if (string.IsNullOrEmpty(token))
        {
            context.Result = new RedirectToPageResult("/Login");
            return;
        }

        var role = context.HttpContext.Session.GetString(SessionKeys.Role) ?? string.Empty;
        var pageType = context.HandlerInstance?.GetType();
        var required = pageType?.GetCustomAttributes(typeof(AuthorizeRoleAttribute), true)
            .OfType<AuthorizeRoleAttribute>()
            .FirstOrDefault();

        if (required != null && required.Roles.Length > 0 && !required.Roles.Contains(role))
        {
            context.Result = new RedirectToPageResult("/AccessDenied");
            return;
        }

        await next();
    }

    private static bool IsPublic(string path)
    {
        return path.Equals("/Login", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/Error", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/NotFound", StringComparison.OrdinalIgnoreCase);
    }
}
