using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Controllers;

/// <summary>
/// Phòng học trực tuyến 1-1 tích hợp Jitsi Meet ngay trong ứng dụng DONET Academy (TV4).
/// </summary>
[Authorize]
public sealed class ClassroomController(BackendApiClient api) : Controller
{
    [HttpGet("/Classroom/Room/{id:int}")]
    public async Task<IActionResult> Room(int id)
    {
        // Tự động ghi nhận điểm danh khi người học / giáo viên mở phòng học
        var joinRes = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/join");
        if (joinRes.Success && joinRes.Value != null)
            return View(joinRes.Value);

        // Nếu buổi học đã nghiệm thu hoặc chỉ xem lại thông tin phòng
        var getRes = await api.GetAsync<SessionDto>($"api/tutoring/sessions/{id}");
        if (getRes.Success && getRes.Value != null)
            return View(getRes.Value);

        TempData["Error"] = !string.IsNullOrWhiteSpace(joinRes.Error) ? joinRes.Error : getRes.Error;
        if (User.IsInRole(Tv1Roles.Teacher)) return Redirect("/Teacher/Classrooms");
        if (User.IsInRole(Tv1Roles.Admin)) return Redirect("/Admin/Moderation");
        return Redirect("/Student/Tutors?tab=bookings");
    }

    [HttpPost("/Classroom/Complete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? ghiChuBuoiHoc)
    {
        var res = await api.PostAsync<SessionDto>(
            $"api/tutoring/sessions/{id}/complete",
            new CompleteSessionRequest(ghiChuBuoiHoc));

        if (!res.Success)
            TempData["Error"] = res.Error;
        else
            TempData["Success"] = "Đã xác nhận hoàn thành nghiệm thu buổi học và quyết toán học phí an toàn!";

        return RedirectToAction(nameof(Room), new { id });
    }
}
