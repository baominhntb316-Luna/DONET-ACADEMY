using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace DONET_Academy.Web.Services;

public sealed record ApiResult<T>(bool Success, T? Value, string Error, HttpStatusCode Status);
public sealed class Tv1ApiClient(IHttpClientFactory factory, IHttpContextAccessor accessor)
{
    public async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body = null, string? token = null, bool anonymous = false)
    {
        try
        {
            var client = factory.CreateClient("Backend");
            using var request = new HttpRequestMessage(method, path);
            if (!anonymous && token == null && accessor.HttpContext != null)
                token = await accessor.HttpContext.GetTokenAsync("access_token");
            if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null) request.Content = JsonContent.Create(body);
            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                // Không render HTML hoặc exception từ dịch vụ ngoài.
                var msg = response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Thông tin đăng nhập không đúng hoặc phiên đã hết hạn.",
                    HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác.",
                    HttpStatusCode.Conflict => "Dữ liệu đã tồn tại hoặc trạng thái không cho phép.",
                    HttpStatusCode.ServiceUnavailable => "Dịch vụ chưa sẵn sàng. Vui lòng thử lại sau.",
                    HttpStatusCode.TooManyRequests => "Quá nhiều yêu cầu. Vui lòng thử lại sau.",
                    HttpStatusCode.BadRequest => "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.",
                    _ => "Không thể thực hiện yêu cầu."
                };
                return new(false, default, msg, response.StatusCode);
            }
            T? value = default;
            if (typeof(T) != typeof(object) && response.StatusCode != HttpStatusCode.NoContent && response.Content.Headers.ContentLength != 0)
                value = await response.Content.ReadFromJsonAsync<T>();
            return new(true, value, "", response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { return new(false, default, "Không kết nối được Backend hoặc dữ liệu phản hồi không hợp lệ.", HttpStatusCode.ServiceUnavailable); }
    }

    public async Task<ApiResult<CurrentUserDto>> LoginAsync(LoginRequest request)
    {
        var token = await SendAsync<AccessTokenDto>(HttpMethod.Post, "api/auth/login", request, anonymous: true);
        if (!token.Success || token.Value == null) return new(false, null, token.Error, token.Status);
        var me = await SendAsync<CurrentUserDto>(HttpMethod.Get, "api/auth/me", token: token.Value.AccessToken);
        if (!me.Success || me.Value == null) return me;
        var person = me.Value;
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, person.MaNguoiDung.ToString()), new(ClaimTypes.Name, person.HoTen),
            new(ClaimTypes.Role, person.Role) };
        var props = new AuthenticationProperties { IsPersistent = false, ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(token.Value.ExpiresIn) };
        props.StoreTokens(new[] { new AuthenticationToken { Name = "access_token", Value = token.Value.AccessToken } });
        await accessor.HttpContext!.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)), props);
        return me;
    }
}
