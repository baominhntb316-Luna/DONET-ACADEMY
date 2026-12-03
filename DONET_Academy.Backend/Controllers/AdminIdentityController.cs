using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class AdminIdentityController(ApplicationDbContext db, ICurrentUserService current, UserManager<ApplicationUser> users, INotificationService notifications) : ControllerBase
{
    [HttpGet("users")]
    public async Task<IActionResult> UsersList() => Ok(await db.TaiKhoans.OrderBy(x => x.MaTaiKhoan).Select(x => new AdminUserDto(
        x.MaTaiKhoan, x.NguoiDung == null ? x.TenDangNhap : x.NguoiDung.HoTen, x.Email,
        x.TaiKhoan_VaiTros.Select(r => r.VaiTro!.TenVaiTro).FirstOrDefault() ?? "", x.TrangThai, x.LyDoKhoa)).ToListAsync());
    [HttpPut("users/{id:int}/lock")]
    public async Task<IActionResult> Lock(int id, LockAccountRequest request)
    {
        var account = await db.TaiKhoans.Include(x => x.NguoiDung).Include(x => x.TaiKhoan_VaiTros).ThenInclude(x => x.VaiTro).SingleOrDefaultAsync(x => x.MaTaiKhoan == id);
        if (account == null) return NotFound();
        if (account.TaiKhoan_VaiTros.Any(x => x.VaiTro!.TenVaiTro == Tv1Roles.Admin)) return Conflict("Không khóa tài khoản quản trị tại đây.");
        if (request.Locked && string.IsNullOrWhiteSpace(request.Reason)) return BadRequest("Cần lý do khóa.");
        account.TrangThai = !request.Locked; account.LyDoKhoa = request.Locked ? request.Reason : null;
        var user = await db.Users.SingleOrDefaultAsync(x => x.MaNguoiDung == account.NguoiDung!.MaNguoiDung);
        if (user != null)
        {
            var result = await users.UpdateSecurityStampAsync(user);
            if (!result.Succeeded) return Conflict("Không thể cập nhật tài khoản.");
        }
        await db.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("teachers")]
    public async Task<IActionResult> Teachers() => Ok(await db.HoSoGiaoViens.Include(x => x.GiaoVien_MonHocs).ThenInclude(x => x.MonHoc)
        .Select(x => new TeacherReviewDto(x.MaHoSoGiaoVien, x.NguoiDung!.HoTen, x.BangCapChungChi, x.UrlHoSo,
            x.TrangThaiDuyet.ToString(), x.LyDoTuChoi, x.NgayDuocThiLai, x.GiaoVien_MonHocs.Select(m => m.MonHoc!.TenMonHoc).ToArray(), x.GiaoVien_MonHocs.Select(m=>new SubjectReviewDto(m.MaMonHoc,m.MonHoc!.TenMonHoc,m.TrangThaiDuyet.ToString())).ToArray())).ToListAsync());
    [HttpPut("teachers/{id:int}/review")]
    public async Task<IActionResult> Review(int id, ReviewTeacherRequest request)
    {
        var teacher = await db.HoSoGiaoViens.Include(x => x.GiaoVien_MonHocs).SingleOrDefaultAsync(x => x.MaHoSoGiaoVien == id);
        if (teacher == null) return NotFound();
        if (teacher.TrangThaiDuyet != TrangThaiHoSoGiaoVien.ChoDuyet) return Conflict("Hồ sơ không còn chờ duyệt.");
        if (!request.Approve && (string.IsNullOrWhiteSpace(request.Reason) || request.RetryAfter == null || request.RetryAfter <= DateTime.UtcNow)) return BadRequest("Cần lý do và thời điểm được nộp lại.");
        teacher.TrangThaiDuyet = request.Approve ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.TuChoi;
        teacher.NguoiDuyet = current.GetCurrentUserId();
        teacher.LyDoTuChoi = request.Approve ? null : request.Reason; teacher.NgayDuocThiLai = request.Approve ? null : request.RetryAfter;
        foreach (var subject in teacher.GiaoVien_MonHocs) subject.TrangThaiDuyet = teacher.TrangThaiDuyet;
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Conflict("Hồ sơ vừa được xử lý."); }
        await notifications.TaoThongBaoAsync(teacher.MaNguoiDung, "Kết quả duyệt hồ sơ", request.Approve ? "Hồ sơ đã được duyệt." : $"Hồ sơ bị từ chối: {request.Reason}");
        return NoContent();
    }
    [HttpPut("teachers/{id:int}/subjects/{subjectId:int}/review")]
    public async Task<IActionResult> ReviewSubject(int id, int subjectId, ReviewTeacherRequest request)
    {
        var subject = await db.GiaoVien_MonHocs.Include(x => x.HoSoGiaoVien).SingleOrDefaultAsync(x => x.MaHoSoGiaoVien == id && x.MaMonHoc == subjectId);
        if (subject == null) return NotFound();
        if (subject.HoSoGiaoVien!.TrangThaiDuyet != TrangThaiHoSoGiaoVien.DaDuyet) return Conflict("Hồ sơ giáo viên chưa được duyệt.");
        if (subject.TrangThaiDuyet != TrangThaiHoSoGiaoVien.ChoDuyet) return Conflict("Môn dạy đã được xử lý.");
        subject.TrangThaiDuyet = request.Approve ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.TuChoi;
        await db.SaveChangesAsync();
        await notifications.TaoThongBaoAsync(subject.HoSoGiaoVien.MaNguoiDung,"Kết quả duyệt môn dạy",request.Approve ? "Môn dạy đã được duyệt." : "Môn dạy chưa được duyệt.");
        return NoContent();
    }
    [HttpGet("settings")]
    public async Task<IActionResult> Settings() => Ok(await db.CauHinhHeThongs.Select(x => new SettingDto(x.Khoa, x.GiaTri, x.MoTa)).ToListAsync());
    [HttpPut("settings")]
    public async Task<IActionResult> SaveSetting(SettingDto request)
    {
        // Chỉ lưu cấu hình nghiệp vụ công khai; không lưu khóa API/mật khẩu ở đây.
        var allowed = new[] { "SiteName", "SupportEmail", "Announcement" };
        if (!allowed.Contains(request.Khoa) || string.IsNullOrWhiteSpace(request.GiaTri) || request.GiaTri.Length > 2000 || request.MoTa?.Length > 250) return BadRequest("Cấu hình không hợp lệ.");
        if (request.Khoa == "SupportEmail" && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(request.GiaTri.Trim())) return BadRequest(new { message = "Email hỗ trợ không hợp lệ." });
        var row = await db.CauHinhHeThongs.SingleOrDefaultAsync(x => x.Khoa == request.Khoa);
        if (row == null) { row = new CauHinhHeThong { Khoa = request.Khoa }; db.CauHinhHeThongs.Add(row); }
        row.GiaTri = request.GiaTri; row.MoTa = request.MoTa;
        await db.SaveChangesAsync(); return NoContent();
    }
    [HttpGet("overview")]
    public async Task<IActionResult> Overview() => Ok(new { totalUsers = await db.TaiKhoans.CountAsync(), totalStudents = await db.HoSoHocSinhs.CountAsync(), totalTeachers = await db.HoSoGiaoViens.CountAsync() });
}
