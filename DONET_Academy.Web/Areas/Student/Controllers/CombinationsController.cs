using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>TV2 — Tổ hợp môn của học sinh (Frontend BFF, form POST + TempData).</summary>
[Area("Student"), Authorize(Roles = AppRoles.Student)]
public sealed class CombinationsController(BackendApiClient api) : Controller
{
    private const string Base = "api/academic/combinations";

    public async Task<IActionResult> Index(int? edit)
    {
        var res = await api.GetAsync<MyCombinationsPageDto>(Base);
        if (!res.Success || res.Value == null)
        {
            ViewData["Error"] = res.Error;
            return View(new MyCombinationsPageDto([], [], AcademicRules.SoMonToHopTuTao, AcademicRules.SoToHopTuTaoToiDa));
        }
        ViewBag.EditId = edit;
        return View(res.Value);
    }

    private IActionResult Done(ApiResult<ApiMessageDto> res, string fallbackOk)
    {
        if (res.Success) TempData["Success"] = res.Value?.Message ?? fallbackOk;
        else TempData["Error"] = res.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Select(int id) =>
        Done(await api.PostAsync<ApiMessageDto>($"{Base}/{id}/select"), "Đã chọn tổ hợp.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unselect(int id) =>
        Done(await api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"{Base}/{id}/select"), "Đã bỏ chọn tổ hợp.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPrimary(int id) =>
        Done(await api.PostAsync<ApiMessageDto>($"{Base}/{id}/primary"), "Đã cập nhật tổ hợp chính.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string tenToHop, string? moTa, int[] maMonHocs)
    {
        if (AcademicRules.KiemTraThongTinToHop(tenToHop, moTa) is { } loi)
        {
            TempData["Error"] = loi;
            return RedirectToAction(nameof(Index));
        }
        var res = await api.PostAsync<CombinationDto>(Base, new SaveCustomCombinationRequest(tenToHop ?? "", moTa, maMonHocs?.ToList() ?? []));
        if (res.Success) TempData["Success"] = $"Đã tạo tổ hợp \"{res.Value?.TenToHop}\".";
        else TempData["Error"] = res.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, string tenToHop, string? moTa, int[] maMonHocs)
    {
        if (AcademicRules.KiemTraThongTinToHop(tenToHop, moTa) is { } loi)
        {
            TempData["Error"] = loi;
            return RedirectToAction(nameof(Index), new { edit = id });
        }
        var res = await api.PutAsync<CombinationDto>($"{Base}/{id}", new SaveCustomCombinationRequest(tenToHop ?? "", moTa, maMonHocs?.ToList() ?? []));
        if (res.Success) TempData["Success"] = "Đã cập nhật tổ hợp.";
        else
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Index), new { edit = id });
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id) =>
        Done(await api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"{Base}/{id}"), "Đã xóa tổ hợp.");
}
