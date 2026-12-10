using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MDMS_Project_RazorPages.Models;

namespace MDMS_Project_RazorPages.Services;

/// <summary>
/// Constant session storage keys for authentication tokens and signed-in user metadata.
/// </summary>
public static class SessionKeys
{
    public const string AccessToken = "AccessToken";
    public const string AccessExpires = "AccessExpires";
    public const string RefreshToken = "RefreshToken";
    public const string UserId = "UserId";
    public const string Role = "Role";
    public const string Name = "Name";
    public const string Email = "Email";
    public const string ZoneId = "ZoneId";
    public const string ZoneName = "ZoneName";
}

/// <summary>
/// Typed HTTP client wrapper for communicating with the MDMS backend API and managing session auth tokens.
/// </summary>
public class MdmsApi
{
    public const string UnauthorizedItemKey = "MdmsApi.Unauthorized";
    public const string ForbiddenItemKey = "MdmsApi.Forbidden";
    public const string NotFoundItemKey = "MdmsApi.NotFound";

    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _client;
    private readonly IHttpContextAccessor _http;

    /// <summary>
    /// Initializes a new <see cref="MdmsApi"/> client with the HTTP factory and current HTTP context accessor.
    /// </summary>
    public MdmsApi(HttpClient client, IHttpContextAccessor http)
    {
        _client = client;
        _http = http;
    }

    /// <summary>
    /// Authenticates with email and password and stores the returned tokens and user profile in session.
    /// </summary>
    public Task<ApiCall<AuthResponseVm>> LoginAsync(string email, string password) =>
        SendAsync<AuthResponseVm>(HttpMethod.Post, "api/Auth/login", new { email, password }, authenticate: false, storeAuth: true);

    /// <summary>
    /// Notifies the API to revoke the current session and clears all local session state.
    /// </summary>
    public async Task LogoutAsync()
    {
        var refresh = _http.HttpContext?.Session.GetString(SessionKeys.RefreshToken);
        try
        {
            await SendAsync<MessageVm>(
                HttpMethod.Post,
                "api/Auth/logout",
                new { refreshToken = refresh ?? string.Empty },
                authenticate: true,
                storeAuth: false);
        }
        finally
        {
            _http.HttpContext?.Session.Clear();
        }
    }

    /// <summary>
    /// Sends an authenticated GET request and deserializes the JSON response as <typeparamref name="T"/>.
    /// </summary>
    public Task<ApiCall<T>> GetAsync<T>(string url) =>
        SendAsync<T>(HttpMethod.Get, url, null, authenticate: true, storeAuth: false);

    /// <summary>
    /// Sends an unauthenticated GET request and deserializes the JSON response as <typeparamref name="T"/>.
    /// </summary>
    public Task<ApiCall<T>> GetPublicAsync<T>(string url) =>
        SendAsync<T>(HttpMethod.Get, url, null, authenticate: false, storeAuth: false);

    /// <summary>
    /// Sends an authenticated POST request with a JSON payload.
    /// </summary>
    public Task<ApiCall<T>> PostAsync<T>(string url, object body) =>
        SendAsync<T>(HttpMethod.Post, url, body, authenticate: true, storeAuth: false);

    /// <summary>
    /// Sends an authenticated PUT request with a JSON payload.
    /// </summary>
    public Task<ApiCall<T>> PutAsync<T>(string url, object body) =>
        SendAsync<T>(HttpMethod.Put, url, body, authenticate: true, storeAuth: false);

    /// <summary>
    /// Sends an authenticated PATCH request with a JSON payload.
    /// </summary>
    public Task<ApiCall<T>> PatchAsync<T>(string url, object body) =>
        SendAsync<T>(HttpMethod.Patch, url, body, authenticate: true, storeAuth: false);

    /// <summary>
    /// Uploads a CSV file as multipart form-data for validation preview or final import.
    /// </summary>
    public async Task<ApiCall<ImportResultVm>> ImportAsync(string url, IFormFile file, bool preview)
    {
        // Buffer the uploaded stream into memory so it can be retried if a 401 token refresh occurs.
        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(buffer.ToArray());
        bytes.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        content.Add(bytes, "file", file.FileName);
        var path = url + (url.Contains('?') ? "&" : "?") + "preview=" + (preview ? "true" : "false");
        return await SendAsync<ImportResultVm>(HttpMethod.Post, path, content, authenticate: true, storeAuth: false);
    }

    /// <summary>
    /// Downloads a binary file (such as a PDF bill or CSV export) from the API, refreshing the token once if needed.
    /// </summary>
    public async Task<DownloadedFile> DownloadAsync(string url)
    {
        HttpResponseMessage response;
        try
        {
            response = await SendRawAsync(HttpMethod.Get, url, null, authenticate: true);
        }
        catch (Exception)
        {
            return new DownloadedFile { Ok = false, Error = "The MDMS API is not reachable. Start the backend on http://localhost:5181." };
        }

        // Retry once if the access token was rejected and a refresh succeeds.
        if (response.StatusCode == HttpStatusCode.Unauthorized && await TryRefreshAsync())
        {
            response.Dispose();
            response = await SendRawAsync(HttpMethod.Get, url, null, authenticate: true);
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await ReadErrorAsync(response);
            response.Dispose();
            return new DownloadedFile { Ok = false, Error = error };
        }

        var data = await response.Content.ReadAsByteArrayAsync();
        var type = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var name = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"');
        response.Dispose();
        return new DownloadedFile { Ok = true, Bytes = data, ContentType = type, FileName = name };
    }

    /// <summary>
    /// Executes an API request, handles token refresh and error parsing, and optionally persists login session data.
    /// </summary>
    private async Task<ApiCall<T>> SendAsync<T>(HttpMethod method, string url, object? body, bool authenticate, bool storeAuth)
    {
        HttpResponseMessage response;
        try
        {
            response = await SendRawAsync(method, url, body, authenticate);
        }
        catch (Exception)
        {
            return ApiCall<T>.Fail(0, "The MDMS API is not reachable. Start the backend on http://localhost:5181.");
        }

        // Retry authenticated requests once on 401 when the refresh cookie yields a new access token.
        if (authenticate && response.StatusCode == HttpStatusCode.Unauthorized && await TryRefreshAsync())
        {
            response.Dispose();
            response = await SendRawAsync(method, url, body, authenticate);
        }

        CaptureRefreshCookie(response);
        var status = (int)response.StatusCode;

        if (_http.HttpContext != null)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                _http.HttpContext.Items[UnauthorizedItemKey] = true;
            else if (response.StatusCode == HttpStatusCode.Forbidden)
                _http.HttpContext.Items[ForbiddenItemKey] = true;
            else if (response.StatusCode == HttpStatusCode.NotFound)
                _http.HttpContext.Items[NotFoundItemKey] = true;
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await ReadErrorAsync(response);
            response.Dispose();
            return ApiCall<T>.Fail(status, error);
        }

        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            response.Dispose();
            return ApiCall<T>.Success(default, status);
        }

        var json = await response.Content.ReadAsStringAsync();
        response.Dispose();
        if (string.IsNullOrWhiteSpace(json))
        {
            return ApiCall<T>.Success(default, status);
        }

        var data = JsonSerializer.Deserialize<T>(json, JsonOpts);
        if (storeAuth && data is AuthResponseVm auth)
        {
            StoreSession(auth);
        }

        return ApiCall<T>.Success(data, status);
    }

    /// <summary>
    /// Builds and sends the underlying <see cref="HttpRequestMessage"/>, attaching bearer and refresh-cookie auth when required.
    /// </summary>
    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body, bool authenticate)
    {
        var request = new HttpRequestMessage(method, url.TrimStart('/'));
        request.Options.Set(SessionBearerTokenHandler.RequireAuthenticationOption, authenticate);

        if (body is HttpContent content)
        {
            request.Content = content;
        }
        else if (body != null)
        {
            var json = JsonSerializer.Serialize(body, JsonOpts);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        if (authenticate)
        {
            await EnsureFreshAccessTokenAsync();
            var session = _http.HttpContext?.Session;
            // Forward the stored refresh token cookie so the API can validate/rotate sessions if needed.
            var refresh = session?.GetString(SessionKeys.RefreshToken);
            if (!string.IsNullOrEmpty(refresh))
            {
                request.Headers.TryAddWithoutValidation("Cookie", "refreshToken=" + refresh);
            }
        }

        return await _client.SendAsync(request);
    }

    /// <summary>
    /// Proactively refreshes the access token when it is within 20 seconds of expiration.
    /// </summary>
    private async Task EnsureFreshAccessTokenAsync()
    {
        var session = _http.HttpContext?.Session;
        var raw = session?.GetString(SessionKeys.AccessExpires);
        if (string.IsNullOrEmpty(raw) || !DateTime.TryParse(raw, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expires))
        {
            return;
        }

        if (expires.ToUniversalTime() <= DateTime.UtcNow.AddSeconds(20))
        {
            await TryRefreshAsync();
        }
    }

    /// <summary>
    /// Calls the token refresh endpoint using the session-stored refresh cookie and updates the access token.
    /// </summary>
    private async Task<bool> TryRefreshAsync()
    {
        var session = _http.HttpContext?.Session;
        var refresh = session?.GetString(SessionKeys.RefreshToken);
        if (string.IsNullOrEmpty(refresh))
        {
            return false;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, "api/Auth/refresh");
        request.Headers.TryAddWithoutValidation("Cookie", "refreshToken=" + refresh);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        var response = await _client.SendAsync(request);
        CaptureRefreshCookie(response);
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
            // Clear the stale session so RequireSessionFilter forces a fresh sign-in.
            session?.Clear();
            return false;
        }

        var json = await response.Content.ReadAsStringAsync();
        response.Dispose();
        var auth = JsonSerializer.Deserialize<AuthResponseVm>(json, JsonOpts);
        if (auth == null || string.IsNullOrEmpty(auth.AccessToken))
        {
            return false;
        }

        session?.SetString(SessionKeys.AccessToken, auth.AccessToken);
        session?.SetString(SessionKeys.AccessExpires, auth.AccessTokenExpiresAt.ToUniversalTime().ToString("o"));
        return true;
    }

    /// <summary>
    /// Persists the authenticated user's tokens, role, identity, and zone context into ASP.NET Core session.
    /// </summary>
    private void StoreSession(AuthResponseVm auth)
    {
        var session = _http.HttpContext?.Session;
        if (session == null || auth.User == null)
        {
            return;
        }

        session.SetString(SessionKeys.AccessToken, auth.AccessToken);
        session.SetString(SessionKeys.AccessExpires, auth.AccessTokenExpiresAt.ToUniversalTime().ToString("o"));
        session.SetString(SessionKeys.UserId, auth.User.Id);
        session.SetString(SessionKeys.Role, auth.User.Role);
        session.SetString(SessionKeys.Name, auth.User.Name);
        session.SetString(SessionKeys.Email, auth.User.Email);
        session.SetString(SessionKeys.ZoneId, auth.User.ZoneId ?? string.Empty);
        session.SetString(SessionKeys.ZoneName, auth.User.ZoneName ?? string.Empty);
    }

    /// <summary>
    /// Extracts the <c>refreshToken</c> value from <c>Set-Cookie</c> response headers and stores it in session.
    /// </summary>
    private void CaptureRefreshCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return;
        }

        foreach (var cookie in cookies)
        {
            const string prefix = "refreshToken=";
            if (!cookie.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Take only the cookie value before any attribute delimiters (e.g., '; HttpOnly').
            var value = cookie.Split(';')[0][prefix.Length..];
            _http.HttpContext?.Session.SetString(SessionKeys.RefreshToken, Uri.UnescapeDataString(value));
        }
    }

    /// <summary>
    /// Extracts a human-readable error message from a failed API response body or HTTP status code.
    /// </summary>
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(text))
        {
            try
            {
                using var doc = JsonDocument.Parse(text);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    {
                        return message.GetString() ?? text;
                    }

                    if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    {
                        var messages = errors.EnumerateObject().SelectMany(error =>
                            error.Value.ValueKind == JsonValueKind.Array
                                ? error.Value.EnumerateArray().Where(message => message.ValueKind == JsonValueKind.String).Select(message => error.Name + ": " + message.GetString())
                                : Enumerable.Empty<string>());
                        var summary = string.Join(" ", messages);
                        if (!string.IsNullOrWhiteSpace(summary)) return summary;
                    }

                    if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                    {
                        return detail.GetString() ?? text;
                    }

                    if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                    {
                        return title.GetString() ?? text;
                    }
                }
            }
            catch (JsonException)
            {
                return text;
            }

            return text;
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has expired. Sign in again.",
            HttpStatusCode.Forbidden => "You do not have permission for this action.",
            HttpStatusCode.NotFound => "The requested record was not found.",
            _ => "The request could not be completed."
        };
    }
}
