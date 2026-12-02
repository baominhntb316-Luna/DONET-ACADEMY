using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;
[Area("Admin")]
public sealed class AccountController(Tv1ApiClient api) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Login() => User.IsInRole(Tv1Roles.Admin) ? RedirectToAction("Index","Dashboard") : View();
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Thông tin không hợp lệ."; return RedirectToAction(nameof(Login)); }
        var result = await api.LoginAsync(new LoginRequest(username,password,Tv1Roles.Admin));
        if (!result.Success) { TempData["Error"] = result.Error; return RedirectToAction(nameof(Login)); }
        return RedirectToAction("Index","Dashboard");
    }
    [HttpPost, Authorize(Roles=Tv1Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await api.SendAsync<object>(HttpMethod.Post,"api/auth/logout");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}
