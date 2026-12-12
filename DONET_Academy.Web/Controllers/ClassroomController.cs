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
            var isTerminalOrClosed = session.DaHoanThanhNghiemThu
                || session.TrangThai == "VangMat"
                || session.TrangThaiDatLich == "DaHuy"
                || session.CoViPhamHoacVangMat;
            if (isTerminalOrClosed || session.HocSinhDaRoiPhong)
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
                    ViewData["JoinFailed"] = true;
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
            var isTerminalOrClosed = session.DaHoanThanhNghiemThu
                || session.TrangThai == "VangMat"
                || session.TrangThaiDatLich == "DaHuy"
                || session.CoViPhamHoacVangMat;
            if (isTerminalOrClosed || session.GiaoVienDaRoiPhong)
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
                    ViewData["JoinFailed"] = true;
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

    [HttpGet("/Classroom/Status/{id:int}"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Status(int id)
    {
        var getRes = await api.GetAsync<SessionDto>($"api/tutoring/sessions/{id}");
        if (!getRes.Success || getRes.Value == null)
            return StatusCode((int)getRes.Status, new { ok = false, error = getRes.Error });

        var s = getRes.Value;
        var trangThaiBadgeClass = s.CoViPhamHoacVangMat
            ? "bg-secondary-subtle text-secondary border"
            : s.DaHoanThanhNghiemThu
                ? "bg-success-subtle text-success border border-success-subtle"
                : (s.TrangThai == "VangMat" || s.TrangThaiDatLich == "DaHuy")
                    ? "bg-secondary-subtle text-secondary border"
                    : s.TrangThai == "DangDienRa"
                        ? "bg-primary-subtle text-primary border border-primary-subtle"
                        : "bg-warning-subtle text-dark border border-warning";
        var trangThaiText = s.CoViPhamHoacVangMat
            ? (s.NhanTrangThaiDong ?? "Đã đóng (vắng mặt)")
            : s.DaHoanThanhNghiemThu
                ? DisplayFormatHelper.StatusText("DaHoanThanh")
                : (s.TrangThaiDatLich == "DaHuy" && s.TrangThai != "VangMat")
                    ? DisplayFormatHelper.StatusText("DaHuy")
                    : DisplayFormatHelper.StatusText(s.TrangThai);

        return Json(new
        {
            ok = true,
            maPhienHoc = s.MaPhienHoc,
            trangThai = s.TrangThai,
            trangThaiText,
            trangThaiBadgeClass,
            coViPhamHoacVangMat = s.CoViPhamHoacVangMat,
            nhanTrangThaiDong = s.NhanTrangThaiDong,
            daHoanThanhNghiemThu = s.DaHoanThanhNghiemThu,
            daCoYeuCauHuy = s.DaCoYeuCauHuy,
            trangThaiYeuCauHuy = s.TrangThaiYeuCauHuy,
            trangThaiDatLich = s.TrangThaiDatLich,
            trangThaiDatLichText = DisplayFormatHelper.StatusText(s.TrangThaiDatLich),
            ghiChuBuoiHoc = s.GhiChuBuoiHoc,
            gioVaoHocSinh = s.GioVaoHocSinh,
            gioVaoGiaoVien = s.GioVaoGiaoVien,
            gioVaoHocSinhText = s.GioVaoHocSinh.HasValue ? $"Đã vào {DisplayFormatHelper.FormatVnTimePeriodSeconds(s.GioVaoHocSinh.Value)}" : "Chưa điểm danh",
            gioVaoGiaoVienText = s.GioVaoGiaoVien.HasValue ? $"Đã vào {DisplayFormatHelper.FormatVnTimePeriodSeconds(s.GioVaoGiaoVien.Value)}" : "Chưa điểm danh",
            hocSinhDaRoiPhong = s.HocSinhDaRoiPhong,
            thoiGianRoiPhongHocSinh = s.ThoiGianRoiPhongHocSinh,
            thoiGianRoiPhongHocSinhText = s.ThoiGianRoiPhongHocSinh.HasValue ? $"Rời lúc {DisplayFormatHelper.FormatVnTimePeriod(s.ThoiGianRoiPhongHocSinh.Value)}" : "",
            giaoVienDaRoiPhong = s.GiaoVienDaRoiPhong,
            thoiGianRoiPhongGiaoVien = s.ThoiGianRoiPhongGiaoVien,
            thoiGianRoiPhongGiaoVienText = s.ThoiGianRoiPhongGiaoVien.HasValue ? $"Rời lúc {DisplayFormatHelper.FormatVnTimePeriod(s.ThoiGianRoiPhongGiaoVien.Value)}" : "",
            hocSinhTamMatKetNoi = s.HocSinhTamMatKetNoi,
            giaoVienTamMatKetNoi = s.GiaoVienTamMatKetNoi,
            batDauThucTeText = s.BatDauThucTe.HasValue ? DisplayFormatHelper.FormatVnDateTime(s.BatDauThucTe.Value) : "—",
            ketThucThucTeText = s.KetThucThucTe.HasValue ? DisplayFormatHelper.FormatVnDateTime(s.KetThucThucTe.Value) : "—"
        });
    }

    [HttpPost("/Classroom/Leave"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Student},{Tv1Roles.Teacher}")]
    public async Task<IActionResult> Leave(int id)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/leave?mode=explicit");
        if (!res.Success)
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Room), new { id });
        }

        var isStudent = User.IsInRole(Tv1Roles.Student);
        var isTeacher = User.IsInRole(Tv1Roles.Teacher);

        if (res.Value != null &&
            ((isStudent && !res.Value.GioVaoHocSinh.HasValue) ||
             (isTeacher && !res.Value.GioVaoGiaoVien.HasValue)))
        {
            TempData["Success"] = "Bạn đã rời phòng chờ trước giờ bắt đầu. Hãy vào lại trước giờ học để điểm danh.";
            return RedirectByRole();
        }

        if (res.Value != null)
        {
            var startUtc = DateTime.SpecifyKind(res.Value.ThoiGianBatDau, DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(res.Value.ThoiGianKetThuc, DateTimeKind.Utc);
            var requiredAt = startUtc + TimeSpan.FromTicks((long)Math.Ceiling((endUtc - startUtc).Ticks * 0.96));
            var isSafeExit = (isStudent && !res.Value.HocSinhDaRoiPhong)
                || (isTeacher && !res.Value.GiaoVienDaRoiPhong)
                || DateTime.UtcNow >= requiredAt
                || res.Value.DaHoanThanhNghiemThu;

            if (isSafeExit)
            {
                TempData["Success"] = isTeacher
                    ? "Buổi dạy đã đạt tối thiểu 96% thời lượng theo quy định. Bạn có thể kết thúc ca học hoặc rời phòng an toàn."
                    : "Buổi học đã đạt tối thiểu 96% thời lượng theo quy định. Bạn đã rời phòng học an toàn.";
                return RedirectByRole();
            }
        }

        if (isTeacher)
        {
            TempData["Success"] = "Bạn đã tạm rời khỏi phòng dạy. Vui lòng vào lại trong vòng 10 phút; nếu quá hạn hệ thống sẽ tự đóng ca và hoàn tiền cho học sinh theo quy định vi phạm (100% nếu chưa qua 50% thời lượng, 85% nếu đã qua/đủ 50%).";
        }
        else
        {
            TempData["Success"] = "Bạn đã tạm rời khỏi phòng học. Vui lòng vào lại trong vòng 10 phút để buổi học tiếp tục.";
        }

        return RedirectToAction(nameof(Room), new { id });
    }

    [HttpPost("/Classroom/LeaveBeacon/{id:int}"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Student},{Tv1Roles.Teacher}")]
    public async Task<IActionResult> LeaveBeacon(int id, [FromQuery] string? mode)
    {
        var normalizedMode = string.Equals(mode, "unload", StringComparison.OrdinalIgnoreCase) ? "unload" : "explicit";
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/leave?mode={normalizedMode}");
        return res.Success
            ? Ok(new { ok = true })
            : StatusCode((int)res.Status, new { ok = false, error = res.Error });
    }

    [HttpPost("/Classroom/KeepAlive/{id:int}"), ValidateAntiForgeryToken, Authorize(Roles = $"{Tv1Roles.Student},{Tv1Roles.Teacher}")]
    public async Task<IActionResult> KeepAlive(int id)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{id}/keep-alive");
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
            TempData["Success"] = "Đã xác nhận hoàn thành buổi học và cộng học phí vào ví thành công!";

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

        TempData["Success"] = "Đã gửi yêu cầu hủy buổi học (hoàn 100% học phí cho học sinh) chờ Quản trị viên duyệt.";
        return Redirect("/Teacher/Classrooms");
    }

    private IActionResult RedirectByRole()
    {
        if (User.IsInRole(Tv1Roles.Teacher)) return Redirect("/Teacher/Classrooms");
        if (User.IsInRole(Tv1Roles.Admin)) return Redirect("/Admin/Moderation");
        return Redirect("/Student/Tutors?tab=bookings");
    }
}
