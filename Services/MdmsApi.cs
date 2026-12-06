using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MDMS_Project_RazorPages.Models;

namespace MDMS_Project_RazorPages.Services;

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

public class MdmsApi
{
    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IHttpClientFactory _factory;
    private readonly IHttpContextAccessor _http;

    public MdmsApi(IHttpClientFactory factory, IHttpContextAccessor http)
    {
        _factory = factory;
        _http = http;
    }

    public Task<ApiCall<AuthResponseVm>> LoginAsync(string email, string password) =>
        SendAsync<AuthResponseVm>(HttpMethod.Post, "api/Auth/login", new { email, password }, authenticate: false, storeAuth: true);

    public async Task LogoutAsync()
    {
        await SendAsync<MessageVm>(HttpMethod.Post, "api/Auth/logout", new { }, authenticate: true, storeAuth: false);
        _http.HttpContext?.Session.Clear();
    }

    public Task<ApiCall<T>> GetAsync<T>(string url) =>
        SendAsync<T>(HttpMethod.Get, url, null, authenticate: true, storeAuth: false);

    public Task<ApiCall<T>> GetPublicAsync<T>(string url) =>
        SendAsync<T>(HttpMethod.Get, url, null, authenticate: false, storeAuth: false);

    public Task<ApiCall<T>> PostAsync<T>(string url, object body) =>
        SendAsync<T>(HttpMethod.Post, url, body, authenticate: true, storeAuth: false);

    public Task<ApiCall<T>> PutAsync<T>(string url, object body) =>
        SendAsync<T>(HttpMethod.Put, url, body, authenticate: true, storeAuth: false);

    public Task<ApiCall<T>> PatchAsync<T>(string url, object body) =>
        SendAsync<T>(HttpMethod.Patch, url, body, authenticate: true, storeAuth: false);

    public async Task<ApiCall<ImportResultVm>> ImportAsync(string url, IFormFile file, bool preview)
    {
        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(buffer.ToArray());
        bytes.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        content.Add(bytes, "file", file.FileName);
        var path = url + (url.Contains('?') ? "&" : "?") + "preview=" + (preview ? "true" : "false");
        return await SendAsync<ImportResultVm>(HttpMethod.Post, path, content, authenticate: true, storeAuth: false);
    }

    public async Task<DownloadedFile> DownloadAsync(string url)
    {
        HttpResponseMessage response;
        try
        {
            response = await SendRawAsync(HttpMethod.Get, url, null, authenticate: true);
        }
        catch (Exception)
        {
            return new DownloadedFile { Ok = false, Error = "The MDMS API is not reachable. Start the backend on http://localhost:5178." };
        }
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

    private async Task<ApiCall<T>> SendAsync<T>(HttpMethod method, string url, object? body, bool authenticate, bool storeAuth)
    {
        HttpResponseMessage response;
        try
        {
            response = await SendRawAsync(method, url, body, authenticate);
        }
        catch (Exception)
        {
            return ApiCall<T>.Fail(0, "The MDMS API is not reachable. Start the backend on http://localhost:5178.");
        }
        if (authenticate && response.StatusCode == HttpStatusCode.Unauthorized && await TryRefreshAsync())
        {
            response.Dispose();
            response = await SendRawAsync(method, url, body, authenticate);
        }

        CaptureRefreshCookie(response);
        var status = (int)response.StatusCode;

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

    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body, bool authenticate)
    {
        var client = _factory.CreateClient("mdms");
        var request = new HttpRequestMessage(method, url.TrimStart('/'));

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
            var token = session?.GetString(SessionKeys.AccessToken);
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var refresh = session?.GetString(SessionKeys.RefreshToken);
            if (!string.IsNullOrEmpty(refresh))
            {
                request.Headers.TryAddWithoutValidation("Cookie", "refreshToken=" + refresh);
            }
        }

        return await client.SendAsync(request);
    }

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

    private async Task<bool> TryRefreshAsync()
    {
        var session = _http.HttpContext?.Session;
        var refresh = session?.GetString(SessionKeys.RefreshToken);
        if (string.IsNullOrEmpty(refresh))
        {
            return false;
        }

        var client = _factory.CreateClient("mdms");
        var request = new HttpRequestMessage(HttpMethod.Post, "api/Auth/refresh");
        request.Headers.TryAddWithoutValidation("Cookie", "refreshToken=" + refresh);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        var response = await client.SendAsync(request);
        CaptureRefreshCookie(response);
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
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

            var value = cookie.Split(';')[0][prefix.Length..];
            _http.HttpContext?.Session.SetString(SessionKeys.RefreshToken, Uri.UnescapeDataString(value));
        }
    }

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
