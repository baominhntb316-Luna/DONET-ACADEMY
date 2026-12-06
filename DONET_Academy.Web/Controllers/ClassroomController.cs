using System.Net;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Controllers;

/// <summary>
/// Phòng học trực tuyến 1-1 tích hợp Jitsi Meet ngay trong ứng dụng DONET Academy (TV4).
/// Phân tách rõ luồng Học sinh / Giáo viên / Admin.
/// </summary>
[Authorize]
public sealed class ClassroomController(BackendApiClient api) : Controller
{
    [HttpGet("/Classroom/Room/{id:int}")]
    public async Task<IActionResult> Room(int id)
    {
        var getRes = await api.GetAsync<SessionDto>($"api/tutoring/sessions/{id}");
        if (!getRes.Success || getRes.Value == null)
        {
            TempData["Error"] = getRes.Error;
            return RedirectByRole();
        }

        var session = getRes.Value;
        var isStudent = User.IsInRole(Tv1Roles.Student);
        var isTeacher = User.IsInRole(Tv1Roles.Teacher);
        var isAdmin = User.IsInRole(Tv1Roles.Admin);

        // Admin giám sát: tuyệt đối không gọi /join
        if (isAdmin && !isTeacher && !isStudent)
        {
            return View("AdminRoom", session);
        }

        // Học sinh
        if (isStudent)
        {
            if (session.DaHoanThanhNghiemThu || session.HocSinhDaRoiPhong)
            {
                return View("StudentRoom", session);
            }

            if (DateTime.UtcNow >= session.ThoiGianBatDau.AddMinutes(-15))
            {
                var joinRes = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/join");
                if (joinRes.Success && joinRes.Value != null)
                {
                    session = joinRes.Value;
                }
                else
                {
                    ViewData["Error"] = joinRes.Error;
                    if (joinRes.Status == HttpStatusCode.Conflict)
                    {
                        var refreshRes = await api.GetAsync<SessionDto>($"api/tutoring/sessions/{id}");
                        if (refreshRes.Success && refreshRes.Value != null)
                            session = refreshRes.Value;
                    }
                }
            }

            return View("StudentRoom", session);
        }

        // Giáo viên
        if (isTeacher)
        {
            if (session.DaHoanThanhNghiemThu || session.GiaoVienDaRoiPhong)
            {
                return View("TeacherRoom", session);
            }

            if (DateTime.UtcNow >= session.ThoiGianBatDau.AddMinutes(-15))
            {
                var joinRes = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/join");
                if (joinRes.Success && joinRes.Value != null)
                {
                    session = joinRes.Value;
                }
                else
                {
                    ViewData["Error"] = joinRes.Error;
                    if (joinRes.Status == HttpStatusCode.Conflict)
                    {
                        var refreshRes = await api.GetAsync<SessionDto>($"api/tutoring/sessions/{id}");
                        if (refreshRes.Success && refreshRes.Value != null)
                            session = refreshRes.Value;
                    }
                }
            }

            return View("TeacherRoom", session);
        }

        return View("AdminRoom", session);
    }

    [HttpPost("/Classroom/Leave"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Student},{Tv1Roles.Teacher}")]
    public async Task<IActionResult> Leave(int id)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/leave");
        if (!res.Success)
        {
            TempData["Error"] = res.Error;
        }
        else if (User.IsInRole(Tv1Roles.Teacher))
        {
            TempData["Success"] = "Bạn đã tạm rời khỏi phòng dạy. Vui lòng vào lại trong vòng 30 phút; nếu quá hạn hệ thống sẽ tự đóng ca và hoàn tiền cho học sinh theo quy định vi phạm (100% nếu chưa qua 50% thời lượng, 60% nếu đã qua/đủ 50%).";
        }
        else
        {
            TempData["Success"] = "Bạn đã tạm rời khỏi phòng học. Vui lòng vào lại trong vòng 15 phút để buổi học tiếp tục.";
        }

        return RedirectToAction(nameof(Room), new { id });
    }

    [HttpPost("/Classroom/LeaveBeacon/{id:int}"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Student},{Tv1Roles.Teacher}")]
    public async Task<IActionResult> LeaveBeacon(int id)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/leave");
        return res.Success
            ? Ok(new { ok = true })
            : StatusCode((int)res.Status, new { ok = false, error = res.Error });
    }

    [HttpPost("/Classroom/Rejoin"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Student},{Tv1Roles.Teacher}")]
    public async Task<IActionResult> Rejoin(int id)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/join");
        if (!res.Success)
            TempData["Error"] = res.Error;
        else
            TempData["Success"] = User.IsInRole(Tv1Roles.Teacher)
                ? "Đã vào lại phòng dạy 1-1 thành công."
                : "Đã vào lại phòng học 1-1 thành công.";

        return RedirectToAction(nameof(Room), new { id });
    }

    [HttpPost("/Classroom/Complete"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Teacher},{Tv1Roles.Admin}")]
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

    [HttpPost("/Classroom/CancelByTeacher"), ValidateAntiForgeryToken, Authorize(Roles = Tv1Roles.Teacher)]
    public async Task<IActionResult> CancelByTeacher(int id, int maDatLich, string lyDoHuy)
    {
        var res = await api.PostAsync<CancellationDto>(
            "api/tutoring/cancellations",
            new CreateCancellationRequest(maDatLich, lyDoHuy));

        if (!res.Success)
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Room), new { id });
        }

        TempData["Success"] = "Đã gửi yêu cầu hủy buổi học và hoàn 100% học phí cho học sinh.";
        return Redirect("/Teacher/Classrooms");
    }

    private IActionResult RedirectByRole()
    {
        if (User.IsInRole(Tv1Roles.Teacher)) return Redirect("/Teacher/Classrooms");
        if (User.IsInRole(Tv1Roles.Admin)) return Redirect("/Admin/Moderation");
        return Redirect("/Student/Tutors?tab=bookings");
    }
}
