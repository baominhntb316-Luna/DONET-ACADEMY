using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class UsersController(Tv1ApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<List<AdminUserDto>>(HttpMethod.Get,"api/admin/users");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new List<AdminUserDto>());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(int id, bool locked, string? reason)
    {
        var result = await api.SendAsync<object>(HttpMethod.Put,$"api/admin/users/{id}/lock",new LockAccountRequest(locked,reason));
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã cập nhật trạng thái." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class TeacherVerificationsController(Tv1ApiClient api) : Controller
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
    public async Task<IActionResult> Review(int id, bool approve, string? reason, int retryDays = 7, bool revoke = false)
    {
        if (!approve && (retryDays < 1 || retryDays > 365)) { TempData["Error"] = "Số ngày chờ không hợp lệ."; return RedirectToAction(nameof(Index)); }
        var result = await api.SendAsync<object>(HttpMethod.Put,$"api/admin/teachers/{id}/review",new ReviewTeacherRequest(approve,reason,approve ? null : DateTime.UtcNow.AddDays(retryDays),revoke));
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã xử lý hồ sơ." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class SettingsController(Tv1ApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<List<SettingDto>>(HttpMethod.Get,"api/admin/settings");
        if (!result.Success) ViewData["Error"] = result.Error;
        ViewBag.PremiumPackages = (await api.GetAsync<List<PremiumDto>>("api/premium")).Value ?? new List<PremiumDto>();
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
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class DashboardController(Tv1ApiClient api) : Controller
{
    public sealed record Overview(int TotalUsers, int TotalStudents, int TotalTeachers);
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<Overview>(HttpMethod.Get,"api/admin/overview");
        if (!result.Success) ViewData["Error"] = result.Error;
        ViewBag.Revenue=(await api.GetAsync<DONET_Academy.Core.Interfaces.AdminRevenueSummaryDto>("api/tv5/admin/revenue")).Value;
        return View(result.Value ?? new Overview(0,0,0));
    }
}
