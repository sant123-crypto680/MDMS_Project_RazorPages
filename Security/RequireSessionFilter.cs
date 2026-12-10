using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS_Project_RazorPages.Security;

/// <summary>
/// Razor Pages filter that enforces an authenticated session and checks <see cref="AuthorizeRoleAttribute"/> permissions.
/// </summary>
public sealed class RequireSessionFilter : IAsyncPageFilter
{
    /// <summary>
    /// No-op hook executed after a Razor Page handler is selected.
    /// </summary>
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    /// <summary>
    /// Verifies an active session token and enforces any <see cref="AuthorizeRoleAttribute"/> on the target PageModel.
    /// </summary>
    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
        if (IsPublic(path))
        {
            await next();
            return;
        }

        // Redirect unauthenticated visitors to the login page when no access token is stored in session.
        var token = context.HttpContext.Session.GetString(SessionKeys.AccessToken);
        if (string.IsNullOrEmpty(token))
        {
            context.Result = new RedirectToPageResult("/Login");
            return;
        }

        // Check whether the PageModel declares role restrictions and verify the session role matches.
        var role = context.HttpContext.Session.GetString(SessionKeys.Role) ?? string.Empty;
        var pageType = context.HandlerInstance?.GetType();
        var required = pageType?.GetCustomAttributes(typeof(AuthorizeRoleAttribute), true)
            .OfType<AuthorizeRoleAttribute>()
            .FirstOrDefault();

        if (required != null && required.Roles.Length > 0 && !required.Roles.Contains(role))
        {
            await LogoutAndRedirectToLoginAsync(context);
            return;
        }

        var executed = await next();
        if (executed.Exception != null) return;

        // Convert failed API authorization and lookup responses into the app's clean session pages.
        if (context.HttpContext.Items.ContainsKey(MdmsApi.UnauthorizedItemKey))
        {
            await LogoutAndRedirectToLoginAsync(context);
            executed.Result = new RedirectToPageResult("/Login");
        }
        else if (context.HttpContext.Items.ContainsKey(MdmsApi.ForbiddenItemKey))
        {
            await LogoutAndRedirectToLoginAsync(context);
            executed.Result = new RedirectToPageResult("/Login");
        }
        // API lookup failures are handled by the page model that made the request. A missing
        // optional endpoint (for example, a dashboard statistic) must not turn an otherwise
        // valid page navigation into a redirect to the global 404 page.
    }

    /// <summary>
    /// Returns true for routes that can be accessed without an authenticated session.
    /// </summary>
    private static bool IsPublic(string path)
    {
        return path.Equals("/Login", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/Error", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/NotFound", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task LogoutAndRedirectToLoginAsync(PageHandlerExecutingContext context)
    {
        var api = context.HttpContext.RequestServices.GetRequiredService<MdmsApi>();
        await api.LogoutAsync();
        context.Result = new RedirectToPageResult("/Login");
    }
}
