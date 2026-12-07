using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace DONET_Academy.Web.Controllers;

public sealed class AccountController(IdentityApiClient api) : Controller
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> RegistrationOptions([FromServices] IMemoryCache cache)
    {
        const string cacheKey = "donet:registration-options";
        if (cache.TryGetValue(cacheKey, out RegistrationOptionsDto? cached) && cached != null)
            return Json(cached);

        var result = await api.SendAsync<RegistrationOptionsDto>(HttpMethod.Get, "api/profiles/options", anonymous: true);
        if (!result.Success || result.Value == null)
            return StatusCode((int)result.Status, new { error = result.Error });

        if (result.Value.Grades.Count > 0 || result.Value.Subjects.Count > 0)
            cache.Set(cacheKey, result.Value, TimeSpan.FromMinutes(5));

        return Json(result.Value);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? role = null) => User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Profile)) : OpenAuthPopup("login", role);
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!ModelState.IsValid || request.Role is not (AppRoles.Student or AppRoles.Teacher)) { TempData["Error"] = "Thông tin không hợp lệ."; return OpenAuthPopup("login", request.Role); }
        var result = await api.LoginAsync(request);
        if (!result.Success) { TempData["Error"] = result.Error; return OpenAuthPopup("login", request.Role); }
        return RedirectToAction(nameof(Profile));
    }
    [HttpGet, AllowAnonymous]
    public IActionResult Register(string? role = null) => User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Profile)) : OpenAuthPopup("register", role);

    private IActionResult OpenAuthPopup(string mode, string? role = null) =>
        RedirectToAction("Index", "Home", new { auth = mode, role = role == AppRoles.Teacher ? "teacher" : "student" });
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Kiểm tra đầy đủ thông tin và mật khẩu tối thiểu 8 ký tự."; return OpenAuthPopup("register", request.Role); }
        var result = await api.SendAsync<object>(HttpMethod.Post, "api/auth/register", request, anonymous: true);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đăng ký thành công. Hãy đăng nhập." : result.Error;
        return OpenAuthPopup(result.Success ? "login" : "register", request.Role);
    }
    [HttpGet, Authorize]
    public async Task<IActionResult> Profile()
    {
        var result = await api.SendAsync<ProfileDto>(HttpMethod.Get, "api/profiles/me");
        if (!result.Success || result.Value == null) { ViewData["Error"] = result.Error; return View(new ProfileDto("",null,null,null,null,null,"Asia/Ho_Chi_Minh")); }
        var me = await api.SendAsync<CurrentUserDto>(HttpMethod.Get, "api/auth/me");
        ViewBag.CurrentUser = me.Value;
        if (User.IsInRole(AppRoles.Student))
        {
            var teachers = await api.SendAsync<List<LookupDto>>(HttpMethod.Get, "api/profiles/teachers");
            var follows = await api.SendAsync<List<LookupDto>>(HttpMethod.Get, "api/profiles/following");
            var learning = await api.SendAsync<System.Text.Json.JsonElement>(HttpMethod.Get, "api/examination/me/missions");
            if (learning.Success) ViewBag.Learning = learning.Value;
            ViewBag.Study = (await api.GetAsync<StudyHistoryDto>("api/profiles/study")).Value;
            ViewBag.Teachers = teachers.Value ?? new List<LookupDto>();
            ViewBag.Following = follows.Value ?? new List<LookupDto>();
            ViewBag.Premium = (await api.SendAsync<PremiumStatusDto>(HttpMethod.Get, "api/premium/me")).Value;
        }
        if (User.IsInRole(AppRoles.Teacher))
        {
            ViewBag.Options = (await api.SendAsync<RegistrationOptionsDto>(HttpMethod.Get, "api/profiles/options", anonymous: true)).Value;
            ViewBag.TeacherStatus = (await api.GetAsync<TeacherProfileStatusDto>("api/profiles/teacher/status")).Value;
        }
        return View(result.Value);
    }
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(ProfileDto request) => await Perform(HttpMethod.Put, "api/profiles/me", request);
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Mật khẩu không hợp lệ."; return RedirectToAction(nameof(Profile)); }
        var result = await api.SendAsync<object>(HttpMethod.Post, "api/auth/change-password", request);
        if (!result.Success) { TempData["Error"] = result.Error; return RedirectToAction(nameof(Profile)); }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Đã đổi mật khẩu. Đăng nhập lại.";
        return RedirectToAction(nameof(Login));
    }
    [HttpPost, Authorize(Roles=AppRoles.Student), ValidateAntiForgeryToken]
    public Task<IActionResult> Follow(int teacherId) => Perform(HttpMethod.Put, $"api/profiles/following/{teacherId}");
    [HttpPost, Authorize(Roles=AppRoles.Student), ValidateAntiForgeryToken]
    public Task<IActionResult> Unfollow(int teacherId) => Perform(HttpMethod.Delete, $"api/profiles/following/{teacherId}");
    [HttpPost, Authorize(Roles=AppRoles.Teacher), ValidateAntiForgeryToken]
    public Task<IActionResult> AddSubject(TeacherSubjectRequest request) => Perform(HttpMethod.Post,"api/profiles/teacher/subjects",request);
    [HttpPost, Authorize(Roles=AppRoles.Teacher), ValidateAntiForgeryToken]
    public Task<IActionResult> Resubmit(TeacherProfileRequest request) => Perform(HttpMethod.Post,"api/profiles/teacher/resubmit",request);
    [HttpPost, Authorize(Roles=AppRoles.Student), ValidateAntiForgeryToken]
    public async Task<IActionResult> Purchase(int packageId, Guid requestId, bool replaceExisting = false)
    {
        var result = await api.PostAsync<PremiumPurchaseDto>("api/premium/purchase", new PremiumPurchaseRequest(packageId,requestId,replaceExisting));
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã đăng ký/gia hạn Premium." : result.Error;
        // Retry khi kết quả không chắc chắn: giữ nguyên mã yêu cầu.
        if (!result.Success && ((int)result.Status >= 500 || (int)result.Status == 409))
        {
            TempData["PremiumRetryPackage"] = packageId;
            TempData["PremiumRetryId"] = requestId.ToString();
        }
        return RedirectToAction("Pricing","Home");
    }
    [HttpPost, Authorize(Roles=AppRoles.Student), ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelPremium(CancelPremiumRequest request)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Thông tin gói không hợp lệ."; return RedirectToAction("Pricing", "Home"); }
        var result = await api.PostAsync<object>("api/premium/cancel", request);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã hủy Premium. Bạn đang dùng gói Tiêu chuẩn." : result.Error;
        return RedirectToAction("Pricing", "Home");
    }
    [HttpGet, Authorize]
    public async Task<IActionResult> Notifications()
    {
        var result = await api.SendAsync<List<NotificationDto>>(HttpMethod.Get, "api/notifications");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new List<NotificationDto>());
    }
    [HttpGet, Authorize]
    public async Task<IActionResult> NotificationCount()
    {
        var result = await api.GetAsync<UnreadCountDto>("api/notifications/unread-count");
        return result.Success ? Json(result.Value) : StatusCode((int)result.Status);
    }
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadNotification(int id)
    {
        var result = await api.SendAsync<object>(HttpMethod.Put,$"api/notifications/{id}/read");
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Notifications));
    }
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadAllNotifications()
    {
        var result=await api.PutAsync<object>("api/notifications/read-all");
        if(!result.Success) TempData["Error"]=result.Error;
        return RedirectToAction(nameof(Notifications));
    }
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await api.SendAsync<object>(HttpMethod.Post,"api/auth/logout");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index","Home");
    }
    [HttpGet, AllowAnonymous] public IActionResult ForgotPassword() => View();
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(EmailRequest request)
    {
        var result=await api.SendAsync<object>(HttpMethod.Post,"api/auth/forgot-password",request,anonymous:true);
        TempData[result.Success ? "Success" : "Error"]=result.Success ? "Nếu tài khoản hợp lệ, hệ thống sẽ gửi email." : result.Error;
        return RedirectToAction(nameof(ForgotPassword));
    }
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(EmailRequest request)
    {
        var result=await api.SendAsync<object>(HttpMethod.Post,"api/auth/resend-confirmation",request,anonymous:true);
        TempData[result.Success ? "Success" : "Error"]=result.Success ? "Nếu tài khoản hợp lệ, hệ thống sẽ gửi email." : result.Error;
        return RedirectToAction(nameof(ForgotPassword));
    }
    [HttpGet, AllowAnonymous] public IActionResult ConfirmEmail(string email,string token) => View(new ConfirmEmailRequest(email,token));
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request)
    {
        var result=await api.SendAsync<object>(HttpMethod.Post,"api/auth/confirm-email",request,anonymous:true);
        TempData[result.Success ? "Success" : "Error"]=result.Success ? "Đã xác minh email." : result.Error;
        return RedirectToAction(nameof(Login));
    }
    [HttpGet, AllowAnonymous] public IActionResult ResetPassword(string email,string token) => View(new ResetPasswordRequest(email,token,"",""));
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var result=await api.SendAsync<object>(HttpMethod.Post,"api/auth/reset-password",request,anonymous:true);
        TempData[result.Success ? "Success" : "Error"]=result.Success ? "Đã đặt lại mật khẩu." : result.Error;
        return result.Success ? RedirectToAction(nameof(Login)) : View(request with { NewPassword="",ConfirmPassword="" });
    }
    [HttpGet, Authorize]
    public async Task<IActionResult> WalletBalance()
    {
        var result = await api.GetAsync<WalletBalanceMiniDto>("api/dashboard/wallet-balance");
        if (!result.Success || result.Value == null)
            return Json(new { soDuKhaDung = 0m, soDuDongBang = 0m, ok = false });
        return Json(new { soDuKhaDung = result.Value.SoDuKhaDung, soDuDongBang = result.Value.SoDuDongBang, ok = true });
    }

    [HttpGet] public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View();
    }
    private async Task<IActionResult> Perform(HttpMethod method, string path, object? body = null)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Dữ liệu không hợp lệ."; return RedirectToAction(nameof(Profile)); }
        var result = await api.SendAsync<object>(method,path,body);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Cập nhật thành công." : result.Error;
        return RedirectToAction(nameof(Profile));
    }
}
