using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/dashboard"), Authorize]
public sealed class DashboardApiController(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IAiTutorService aiTutorService,
    IRevenueReportService revenueReportService) : ControllerBase
{
    [HttpGet("wallet-balance")]
    public async Task<ActionResult<WalletBalanceMiniDto>> GetWalletBalance(CancellationToken ct)
    {
        var userId = currentUser.GetCurrentUserId();
        var wallet = await db.ViTiens.AsNoTracking().FirstOrDefaultAsync(v => v.MaNguoiDung == userId, ct);
        return Ok(new WalletBalanceMiniDto(wallet?.SoDuKhaDung ?? 0m, wallet?.SoDuDongBang ?? 0m));
    }

    [HttpGet("student"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<ActionResult<StudentDashboardDto>> GetStudentDashboard(CancellationToken ct)
    {
        var userId = currentUser.GetCurrentUserId();
        var student = await db.HoSoHocSinhs
            .AsNoTracking()
            .Include(h => h.NguoiDung)
            .Include(h => h.KhoiLop)
            .Include(h => h.CapDo)
            .FirstOrDefaultAsync(h => h.MaNguoiDung == userId, ct);

        if (student == null) return NotFound(new ApiErrorDto("Không tìm thấy hồ sơ học sinh."));

        var wallet = await db.ViTiens.AsNoTracking().FirstOrDefaultAsync(v => v.MaNguoiDung == userId, ct);
        var quota = await aiTutorService.GetQuotaAsync(student.MaHoSoHocSinh, ct);
        var isPremium = student.MaGoiPremium.HasValue && student.NgayHetHanPremium.HasValue && student.NgayHetHanPremium.Value > DateTime.UtcNow;

        // Khóa học đã đăng ký (hoặc gợi ý top 4 khóa đang mở bán nếu chưa đăng ký) — cùng luật với kho khóa học TV2.
        var enrolledCourseIds = await db.DangKyKhoaHocs
            .AsNoTracking()
            .Where(d => d.MaHoSoHocSinh == student.MaHoSoHocSinh && d.TrangThai)
            .OrderByDescending(d => d.NgayDangKy)
            .Select(d => d.MaKhoaHoc)
            .ToListAsync(ct);

        var completedLessonIds = await db.TienDoBaiHocs
            .AsNoTracking()
            .Where(t => t.MaHoSoHocSinh == student.MaHoSoHocSinh && t.DaHoanThanh)
            .Select(t => t.MaBaiHoc)
            .ToListAsync(ct);
        var completedSet = completedLessonIds.ToHashSet();

        var coursesQuery = db.KhoaHocTriThucs
            .AsNoTracking()
            .Include(k => k.MonHoc)
            .Include(k => k.ChuongHocs).ThenInclude(c => c.BaiHocs);

        List<KhoaHocTriThuc> rawCourses;
        if (enrolledCourseIds.Count > 0)
        {
            // Khóa đã mua luôn hiện (kể cả khi Admin ngừng phát hành / ẩn môn — học sinh vẫn học tiếp),
            // giữ thứ tự 4 khóa mua gần nhất (Where ... Contains không giữ thứ tự của danh sách id).
            var ganNhat = enrolledCourseIds.Take(4).ToList();
            rawCourses = (await coursesQuery.Where(k => ganNhat.Contains(k.MaKhoaHoc)).ToListAsync(ct))
                .OrderBy(k => ganNhat.IndexOf(k.MaKhoaHoc))
                .ToList();
        }
        else
        {
            // Gợi ý: chỉ khóa đang mở bán (đã phát hành, môn chưa ẩn, có bài học), ưu tiên đúng khối của học sinh, mới nhất trước.
            var khoi = student.MaKhoiLop;
            rawCourses = await coursesQuery
                .Where(k => k.DaPhatHanh && k.MonHoc != null && k.MonHoc.TrangThai && k.ChuongHocs.Any(c => c.BaiHocs.Any()))
                .OrderBy(k => k.MaKhoiLop == null || k.MaKhoiLop == khoi ? 0 : 1)
                .ThenByDescending(k => k.NgayTao)
                .ThenBy(k => k.MaKhoaHoc)
                .Take(4)
                .ToListAsync(ct);
        }

        var courseDtos = rawCourses.Select(k =>
        {
            var lessons = k.ChuongHocs.SelectMany(c => c.BaiHocs).Select(b => b.MaBaiHoc).ToList();
            var total = lessons.Count;
            var done = lessons.Count(id => completedSet.Contains(id));
            // Làm tròn giống trang khóa học TV2 (Tv2Shared.Percent): 12,5% → 13%, không phải 12%.
            var pct = total > 0 ? (int)Math.Round(100.0 * Math.Min(done, total) / total, MidpointRounding.AwayFromZero) : 0;
            return new DashboardCourseSummaryDto(
                k.MaKhoaHoc,
                k.TenKhoaHoc,
                k.MonHoc?.TenMonHoc ?? "Môn học",
                k.GiaTien,
                enrolledCourseIds.Contains(k.MaKhoaHoc),
                total,
                done,
                pct);
        }).ToList();

        // Nhiệm vụ hôm nay (theo ngày VN UTC+7)
        var vnToday = MissionProgressService.VietnameseDay(DateTime.UtcNow);
        var todayMissions = await db.NhiemVuNgays
            .AsNoTracking()
            .Include(n => n.MauNhiemVu)
            .Where(n => n.NgayApDung == vnToday)
            .OrderBy(n => n.MaNhiemVuNgay)
            .ToListAsync(ct);

        var progressMap = await db.TienDoNhiemVus
            .AsNoTracking()
            .Where(t => t.MaHoSoHocSinh == student.MaHoSoHocSinh && todayMissions.Select(m => m.MaNhiemVuNgay).Contains(t.MaNhiemVuNgay))
            .ToDictionaryAsync(t => t.MaNhiemVuNgay, ct);

        var missionDtos = todayMissions.Select(m =>
        {
            progressMap.TryGetValue(m.MaNhiemVuNgay, out var prog);
            return new DashboardMissionSummaryDto(
                m.MaNhiemVuNgay,
                m.ScheduledName ?? m.MauNhiemVu?.TenNhiemVu ?? "Nhiệm vụ hàng ngày",
                prog?.TienDoHienTai ?? 0,
                m.SoLuongYeuCau,
                m.Reward > 0 ? m.Reward : (m.MauNhiemVu?.PhanThuongXP ?? 50),
                prog?.DaHoanThanh ?? false,
                prog?.DaNhanThuong ?? false);
        }).ToList();

        // Buổi học 1-1 sắp tới / đang diễn ra
        var sessions = await db.PhienHoc1V1s
            .AsNoTracking()
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Where(p => p.DatLich != null &&
                        p.DatLich.MaHoSoHocSinh == student.MaHoSoHocSinh &&
                        p.DatLich.TrangThai != TrangThaiDatLich.DaHuy &&
                        p.DatLich.TrangThai != TrangThaiDatLich.HoanThanh)
            .OrderBy(p => p.DatLich!.LichRanhGiaoVien!.ThoiGianBatDau)
            .Take(5)
            .ToListAsync(ct);

        var sessionDtos = sessions.Select(p => new DashboardSessionSummaryDto(
            p.MaPhienHoc,
            p.MaDatLich,
            p.DatLich!.LichRanhGiaoVien?.MonHoc?.TenMonHoc ?? "Môn học",
            p.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên DONET",
            p.DatLich.LichRanhGiaoVien?.ThoiGianBatDau ?? p.DatLich.ThoiGianDat,
            p.DatLich.LichRanhGiaoVien?.ThoiGianKetThuc ?? p.DatLich.ThoiGianDat.AddMinutes(90),
            p.MaPhong,
            $"/Classroom/Room/{p.MaPhienHoc}",
            p.TrangThai.ToString(),
            p.DatLich.GiaTien)).ToList();

        return Ok(new StudentDashboardDto(
            student.NguoiDung?.HoTen ?? "Học sinh DONET",
            student.KhoiLop?.TenKhoi ?? "THPT",
            student.DiemXP,
            student.CapDo?.TenCapDo ?? "Tân Binh",
            isPremium,
            student.NgayHetHanPremium,
            wallet?.SoDuKhaDung ?? 0m,
            wallet?.SoDuDongBang ?? 0m,
            quota.SoLuotDaDung,
            quota.SoLuotToiDaNgay,
            courseDtos,
            missionDtos,
            sessionDtos));
    }

    [HttpGet("teacher"), Authorize(Roles = Tv1Roles.Teacher)]
    public async Task<ActionResult<TeacherDashboardDto>> GetTeacherDashboard(CancellationToken ct)
    {
        var userId = currentUser.GetCurrentUserId();
        var teacher = await db.HoSoGiaoViens
            .AsNoTracking()
            .Include(g => g.NguoiDung)
            .Include(g => g.GiaoVien_MonHocs).ThenInclude(gm => gm.MonHoc)
            .FirstOrDefaultAsync(g => g.MaNguoiDung == userId, ct);

        if (teacher == null) return NotFound(new ApiErrorDto("Không tìm thấy hồ sơ giáo viên."));

        var wallet = await db.ViTiens.AsNoTracking().FirstOrDefaultAsync(v => v.MaNguoiDung == userId, ct);
        var vnNow = DateTime.UtcNow.AddHours(7);
        var revenue = await revenueReportService.GetTeacherRevenueSummaryAsync(teacher.MaHoSoGiaoVien, vnNow.Month, vnNow.Year, ct);

        var reviewCount = await db.DanhGias
            .AsNoTracking()
            .CountAsync(r => r.DatLich != null &&
                             r.DatLich.LichRanhGiaoVien != null &&
                             r.DatLich.LichRanhGiaoVien.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien, ct);

        var openSlotCount = await db.LichRanhGiaoViens
            .AsNoTracking()
            .CountAsync(s => s.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien &&
                             s.TrangThai == TrangThaiLichRanh.Trong &&
                             s.ThoiGianBatDau > DateTime.UtcNow, ct);

        var upcomingSessions = await db.PhienHoc1V1s
            .AsNoTracking()
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Where(p => p.DatLich != null &&
                        p.DatLich.LichRanhGiaoVien != null &&
                        p.DatLich.LichRanhGiaoVien.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien &&
                        p.DatLich.TrangThai != TrangThaiDatLich.DaHuy &&
                        p.DatLich.TrangThai != TrangThaiDatLich.HoanThanh)
            .OrderBy(p => p.DatLich!.LichRanhGiaoVien!.ThoiGianBatDau)
            .Take(6)
            .ToListAsync(ct);

        var sessionDtos = upcomingSessions.Select(p => new DashboardSessionSummaryDto(
            p.MaPhienHoc,
            p.MaDatLich,
            p.DatLich!.LichRanhGiaoVien?.MonHoc?.TenMonHoc ?? "Môn học",
            p.DatLich.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            p.DatLich.LichRanhGiaoVien?.ThoiGianBatDau ?? p.DatLich.ThoiGianDat,
            p.DatLich.LichRanhGiaoVien?.ThoiGianKetThuc ?? p.DatLich.ThoiGianDat.AddMinutes(90),
            p.MaPhong,
            $"/Classroom/Room/{p.MaPhienHoc}",
            p.TrangThai.ToString(),
            p.DatLich.GiaTien)).ToList();

        var approvedSubjects = teacher.GiaoVien_MonHocs
            .Where(m => m.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet && m.MonHoc != null)
            .Select(m => m.MonHoc!.TenMonHoc)
            .Distinct()
            .ToList();

        return Ok(new TeacherDashboardDto(
            teacher.NguoiDung?.HoTen ?? "Giáo viên DONET",
            teacher.GioiThieu,
            teacher.BangCapChungChi,
            reviewCount == 0 ? 0.0 : Math.Round(teacher.DanhGiaTB, 2),
            reviewCount,
            teacher.TrangThaiDuyet.ToString(),
            wallet?.SoDuKhaDung ?? 0m,
            revenue.TongThuNhapThang,
            revenue.SoBuoiDayThang,
            revenue.TiLeSanHienTai,
            openSlotCount,
            approvedSubjects,
            sessionDtos));
    }
}
