using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;
[Area("Admin")]
public sealed class AccountController(IdentityApiClient api) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Login() => User.IsInRole(AppRoles.Admin) ? Redirect("/Admin/Dashboard") : View();
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Thông tin không hợp lệ."; return Redirect("/Admin"); }
        var result = await api.LoginAsync(new LoginRequest(username, password, AppRoles.Admin));
        if (!result.Success) { TempData["Error"] = result.Error; return Redirect("/Admin"); }
        return Redirect("/Admin/Dashboard");
    }
    [HttpPost, Authorize(Roles = AppRoles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await api.SendAsync<object>(HttpMethod.Post, "api/auth/logout");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/Admin");
    }
}
