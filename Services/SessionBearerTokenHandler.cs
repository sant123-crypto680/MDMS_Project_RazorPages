using System.Net.Http.Headers;

namespace MDMS_Project_RazorPages.Services;

/// <summary>Attaches the current session JWT to requests marked for API authentication.</summary>
public sealed class SessionBearerTokenHandler : DelegatingHandler
{
    public static readonly HttpRequestOptionsKey<bool> RequireAuthenticationOption = new("Mdms.RequireAuthentication");
    private readonly IHttpContextAccessor _http;

    public SessionBearerTokenHandler(IHttpContextAccessor http) => _http = http;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Options.TryGetValue(RequireAuthenticationOption, out var authenticate) && authenticate)
        {
            var token = _http.HttpContext?.Session.GetString(SessionKeys.AccessToken);
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
