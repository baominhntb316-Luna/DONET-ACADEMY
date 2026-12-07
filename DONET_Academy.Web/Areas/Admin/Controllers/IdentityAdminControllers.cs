using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class UsersController(IdentityApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<List<AdminUserDto>>(HttpMethod.Get,"api/admin/users");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new List<AdminUserDto>());
    }
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await api.GetAsync<AdminAccountDetails>($"api/admin/users/{id}");
        if (!result.Success || result.Value == null) return StatusCode((int)result.Status, result.Error);
        var roles = await api.GetAsync<List<AdminRoleDto>>("api/admin/roles");
        var options = await api.GetAsync<RegistrationOptionsDto>("api/profiles/options");
        if (!roles.Success || !options.Success) ViewData["Error"] = roles.Success ? options.Error : roles.Error;
        ViewBag.Roles = roles.Value;
        ViewBag.Grades = options.Value?.Grades;
        return View(result.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Role(int id, AccountRoleChange change)
    {
        var result = await api.PutAsync<object>($"api/admin/users/{id}/role", change);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã cập nhật vai trò." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Roles()
    {
        var result = await api.GetAsync<List<AdminRoleDto>>("api/admin/roles");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? []);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(AdminRoleDto role)
    {
        var result = await api.PostAsync<object>("api/admin/roles", role);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã tạo vai trò." : result.Error;
        return RedirectToAction(nameof(Roles));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(string name)
    {
        var result = await api.DeleteAsync($"api/admin/roles/{Uri.EscapeDataString(name)}");
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã xóa vai trò." : result.Error;
        return RedirectToAction(nameof(Roles));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Description(string name, UpdateRoleDescription request)
    {
        var result = await api.PutAsync<object>($"api/admin/roles/{Uri.EscapeDataString(name)}", request);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã cập nhật mô tả vai trò." : result.Error;
        return RedirectToAction(nameof(Roles));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(int id, bool locked, string? reason)
    {
        var result = await api.SendAsync<object>(HttpMethod.Put,$"api/admin/users/{id}/lock",new LockAccountRequest(locked,reason));
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã cập nhật trạng thái." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class TeacherVerificationsController(IdentityApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<List<TeacherReviewDto>>(HttpMethod.Get,"api/admin/teachers");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new List<TeacherReviewDto>());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewSubject(int id,int subjectId,bool approve,bool revoke=false,string? reason=null)
    {
        var result=await api.SendAsync<object>(HttpMethod.Put,$"api/admin/teachers/{id}/subjects/{subjectId}/review",new ReviewTeacherRequest(approve,reason,null,revoke));
        TempData[result.Success ? "Success" : "Error"]=result.Success ? "Đã cập nhật môn dạy." : result.Error;
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool approve, string? reason, string version, int retryDays = 7, bool revoke = false)
    {
        if (!approve && (retryDays < 1 || retryDays > 365)) { TempData["Error"] = "Số ngày chờ không hợp lệ."; return RedirectToAction(nameof(Index)); }
        var result = await api.SendAsync<object>(HttpMethod.Put,$"api/admin/teachers/{id}/review",new ReviewTeacherRequest(approve,reason,approve ? null : DateTime.UtcNow.AddDays(retryDays),revoke,version));
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã xử lý hồ sơ." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class SettingsController(IdentityApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var settingsTask = api.SendAsync<List<SettingDto>>(HttpMethod.Get, "api/admin/settings");
        var premiumTask = api.GetAsync<List<PremiumDto>>("api/premium");
        var cancelPolicyTask = api.GetAsync<CancelPolicyDto>("api/tutoring/cancellations/policy");
        var revenueTask = api.GetAsync<AdminRevenueSummaryDto>("api/finance/admin/revenue");
        await Task.WhenAll(settingsTask, premiumTask, cancelPolicyTask, revenueTask);

        var result = settingsTask.Result;
        var premiumRes = premiumTask.Result;
        var cancelPolicyRes = cancelPolicyTask.Result;
        var revenueRes = revenueTask.Result;

        if (!result.Success) ViewData["Error"] = result.Error;
        else if (!cancelPolicyRes.Success) ViewData["Error"] = cancelPolicyRes.Error;
        else if (!revenueRes.Success) ViewData["Error"] = revenueRes.Error;

        ViewBag.PremiumPackages = premiumRes.Value ?? new List<PremiumDto>();
        ViewBag.CancelPolicy = cancelPolicyRes.Success ? cancelPolicyRes.Value : null;
        ViewBag.CommissionRate = revenueRes.Success && revenueRes.Value != null ? revenueRes.Value.TiLeSanHienTai : 0.20;
        return View(result.Value ?? new List<SettingDto>());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePremiumPackage(int? id, PremiumPackageRequest request)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Thông tin gói không hợp lệ."; return RedirectToAction(nameof(Index)); }
        var result = id.HasValue ? await api.PutAsync<object>($"api/premium/packages/{id.Value}", request) : await api.PostAsync<object>("api/premium/packages", request);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã lưu gói Premium." : result.Error;
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(SettingDto request)
    {
        var result = await api.SendAsync<object>(HttpMethod.Put,"api/admin/settings",request);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã lưu cấu hình." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class DashboardController(IdentityApiClient api) : Controller
{
    public sealed record Overview(int TotalUsers, int TotalStudents, int TotalTeachers);
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<Overview>(HttpMethod.Get,"api/admin/overview");
        if (!result.Success) ViewData["Error"] = result.Error;
        var revenueRes = await api.GetAsync<AdminRevenueSummaryDto>("api/finance/admin/revenue");
        if (!revenueRes.Success && ViewData["Error"] == null) ViewData["Error"] = revenueRes.Error;
        ViewBag.Revenue = revenueRes.Success ? revenueRes.Value : null;
        return View(result.Value ?? new Overview(0,0,0));
    }
}
