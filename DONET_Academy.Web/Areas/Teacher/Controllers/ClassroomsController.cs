using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

/// <summary>
/// TV4 (Minh) — Phòng học trực tuyến 1-1 & Nghiệm thu buổi dạy (Frontend BFF).
/// </summary>
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher)]
public sealed class ClassroomsController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var res = await api.GetAsync<List<SessionDto>>("api/tutoring/sessions/my");
        if (!res.Success) ViewData["Error"] = res.Error;
        return View(res.Success ? (res.Value ?? []) : new List<SessionDto>());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int id)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/join");
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = $"Đã điểm danh mở lớp {res.Value?.MaPhong}. Link phòng: {res.Value?.LinkPhongHoc}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? ghiChuBuoiHoc)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/complete", new CompleteSessionRequest(ghiChuBuoiHoc));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã xác nhận hoàn thành nghiệm thu buổi học và quyết toán thu nhập vào ví!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestCancel(int maDatLich, string lyDoHuy)
    {
        var res = await api.PostAsync<CancellationDto>("api/tutoring/cancellations", new CreateCancellationRequest(maDatLich, lyDoHuy));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã gửi yêu cầu hủy ca dạy (học sinh sẽ được hoàn 100%) chờ Admin duyệt.";
        return RedirectToAction(nameof(Index));
    }
}
