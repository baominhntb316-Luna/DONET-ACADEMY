using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace DONET_Academy.Web.Services;

public sealed record ApiResult<T>(bool Success, T? Value, string Error, HttpStatusCode Status);

/// <summary>
/// HTTP Client chuẩn dùng chung cho cả 5 thành viên (TV1–TV5) trong mô hình Frontend BFF (evolve_01).
/// Tự động đính Bearer Token từ HTTP-only Cookie, chuẩn hóa thông báo lỗi an toàn và hỗ trợ GET/POST/PUT/DELETE.
/// </summary>
public class BackendApiClient(IHttpClientFactory factory, IHttpContextAccessor accessor)
{
    public Task<ApiResult<T>> GetAsync<T>(string path, bool anonymous = false) =>
        SendAsync<T>(HttpMethod.Get, path, null, null, anonymous);

    public Task<ApiResult<T>> PostAsync<T>(string path, object? body = null, bool anonymous = false) =>
        SendAsync<T>(HttpMethod.Post, path, body, null, anonymous);

    public Task<ApiResult<T>> PutAsync<T>(string path, object? body = null, bool anonymous = false) =>
        SendAsync<T>(HttpMethod.Put, path, body, null, anonymous);

    public Task<ApiResult<object>> DeleteAsync(string path, bool anonymous = false) =>
        SendAsync<object>(HttpMethod.Delete, path, null, null, anonymous);

    public async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string path,
        object? body = null,
        string? token = null,
        bool anonymous = false)
    {
        try
        {
            var client = factory.CreateClient("Backend");
            using var request = new HttpRequestMessage(method, path);
            if (!anonymous && token == null && accessor.HttpContext != null)
                token = await accessor.HttpContext.GetTokenAsync("access_token");
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null)
                request.Content = JsonContent.Create(body);

            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var safeMessage = await TryExtractSafeErrorMessageAsync(response);
                return new(false, default, safeMessage, response.StatusCode);
            }

            T? value = default;
            if (typeof(T) != typeof(object) &&
                response.StatusCode != HttpStatusCode.NoContent &&
                response.Content.Headers.ContentLength != 0)
            {
                value = await response.Content.ReadFromJsonAsync<T>();
            }
            return new(true, value, "", response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new(false, default, "Không kết nối được máy chủ Backend API hoặc dữ liệu phản hồi không hợp lệ.", HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<ApiResult<CurrentUserDto>> LoginAsync(LoginRequest request)
    {
        var token = await SendAsync<AccessTokenDto>(HttpMethod.Post, "api/auth/login", request, anonymous: true);
        if (!token.Success || token.Value == null) return new(false, null, token.Error, token.Status);
        var me = await SendAsync<CurrentUserDto>(HttpMethod.Get, "api/auth/me", token: token.Value.AccessToken);
        if (!me.Success || me.Value == null) return me;

        var person = me.Value;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, person.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, person.HoTen),
            new(ClaimTypes.Role, person.Role)
        };
        var props = new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(token.Value.ExpiresIn)
        };
        props.StoreTokens(new[] { new AuthenticationToken { Name = "access_token", Value = token.Value.AccessToken } });
        await accessor.HttpContext!.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            props);
        return me;
    }

    private static async Task<string> TryExtractSafeErrorMessageAsync(HttpResponseMessage response)
    {
        var fallback = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Thông tin đăng nhập không đúng hoặc phiên đã hết hạn.",
            HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác này.",
            HttpStatusCode.NotFound => "Không tìm thấy dữ liệu yêu cầu.",
            HttpStatusCode.Conflict => "Dữ liệu đã tồn tại hoặc xung đột trạng thái (vui lòng tải lại).",
            HttpStatusCode.ServiceUnavailable => "Dịch vụ chưa sẵn sàng. Vui lòng thử lại sau.",
            HttpStatusCode.TooManyRequests => "Quá nhiều yêu cầu. Vui lòng thử lại sau ít phút.",
            HttpStatusCode.BadRequest => "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.",
            _ => "Không thể thực hiện yêu cầu."
        };

        try
        {
            var mediaType = response.Content.Headers.ContentType?.MediaType;
            if (mediaType is not ("application/json" or "application/problem+json"))
                return fallback;

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.String)
            {
                var text = root.GetString();
                if (!string.IsNullOrWhiteSpace(text) && text.Length <= 260) return text;
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("errors", out var errorsEl))
                {
                    if (errorsEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in errorsEl.EnumerateArray())
                        {
                            var text = item.GetString();
                            if (!string.IsNullOrWhiteSpace(text) && text.Length <= 260) return text;
                        }
                    }
                    else if (errorsEl.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var field in errorsEl.EnumerateObject())
                        {
                            if (field.Value.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var item in field.Value.EnumerateArray())
                                {
                                    var text = item.GetString();
                                    if (!string.IsNullOrWhiteSpace(text) && text.Length <= 260) return text;
                                }
                            }
                        }
                    }
                }
                foreach (var prop in new[] { "message", "Message", "detail", "title" })
                {
                    if (root.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.String)
                    {
                        var text = el.GetString();
                        if (!string.IsNullOrWhiteSpace(text) && text.Length <= 260 &&
                            !string.Equals(text, "One or more validation errors occurred.", StringComparison.OrdinalIgnoreCase))
                            return text;
                    }
                }
            }
        }
        catch
        {
            // Bỏ qua lỗi parse để luôn trả fallback an toàn, không lộ stack trace
        }

        return fallback;
    }
}
