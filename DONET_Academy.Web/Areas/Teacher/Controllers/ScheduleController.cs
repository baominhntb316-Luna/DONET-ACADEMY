using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

/// <summary>
/// TV4 (Minh) — Quản lý Lịch rảnh dạy 1-1 (Frontend BFF).
/// </summary>
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher)]
public sealed class ScheduleController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var res = await api.GetAsync<TeacherSchedulePageDto>("api/tutoring/schedule/my");
        if (!res.Success) ViewData["Error"] = res.Error;
        return View(res.Success && res.Value != null
            ? res.Value
            : new TeacherSchedulePageDto([], []));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int maMonHoc, DateTime thoiGianBatDau, DateTime thoiGianKetThuc, decimal giaTien)
    {
        var res = await api.PostAsync<SlotDto>(
            "api/tutoring/schedule",
            new CreateSlotRequest(maMonHoc, DateTime.SpecifyKind(thoiGianBatDau, DateTimeKind.Unspecified), DateTime.SpecifyKind(thoiGianKetThuc, DateTimeKind.Unspecified), giaTien));

        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã mở khung giờ rảnh dạy 1-1 thành công!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int maMonHoc, DateTime thoiGianBatDau, DateTime thoiGianKetThuc, decimal giaTien, string? rowVersionBase64)
    {
        var res = await api.PutAsync<SlotDto>(
            $"api/tutoring/schedule/{id}",
            new UpdateSlotRequest(maMonHoc, DateTime.SpecifyKind(thoiGianBatDau, DateTimeKind.Unspecified), DateTime.SpecifyKind(thoiGianKetThuc, DateTimeKind.Unspecified), giaTien, rowVersionBase64));

        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã cập nhật khung giờ rảnh.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var res = await api.DeleteAsync($"api/tutoring/schedule/{id}");
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã xóa khung giờ rảnh.";
        return RedirectToAction(nameof(Index));
    }
}
