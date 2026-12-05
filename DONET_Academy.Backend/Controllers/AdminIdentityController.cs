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
    public async Task<IActionResult> UsersList()
    {
        var accounts = await db.TaiKhoans.AsNoTracking().OrderBy(x => x.MaTaiKhoan)
            .Select(x => new { x.MaTaiKhoan, x.TenDangNhap, x.Email, x.TrangThai, x.LyDoKhoa }).ToListAsync();
        // Dùng khóa ngoại thật, không dựa vào collection navigation chưa được nạp.
        var people = await db.NguoiDungs.AsNoTracking().Select(x => new { x.MaNguoiDung, x.MaTaiKhoan, x.HoTen }).ToListAsync();
        var identityRoles = await (from user in db.Users.AsNoTracking()
                                   join link in db.UserRoles.AsNoTracking() on user.Id equals link.UserId
                                   join role in db.Roles.AsNoTracking() on link.RoleId equals role.Id
                                   select new { user.MaNguoiDung, Role = role.Name }).ToListAsync();
        var domainRoles = await (from link in db.TaiKhoan_VaiTros.AsNoTracking()
                                 join role in db.VaiTros.AsNoTracking() on link.MaVaiTro equals role.MaVaiTro
                                 select new { link.MaTaiKhoan, Role = role.TenVaiTro }).ToListAsync();
        return Ok(accounts.Select(account =>
        {
            var person = people.SingleOrDefault(x => x.MaTaiKhoan == account.MaTaiKhoan);
            var actual = person == null ? Array.Empty<string>() : identityRoles.Where(x => x.MaNguoiDung == person.MaNguoiDung)
                .Select(x => x.Role).OfType<string>().Distinct().ToArray();
            var legacy = domainRoles.Where(x => x.MaTaiKhoan == account.MaTaiKhoan).Select(x => x.Role).Distinct().ToArray();
            var roles = actual.Length > 0 ? actual : legacy;
            var role = roles.Contains(Tv1Roles.Admin) ? Tv1Roles.Admin : roles.Length == 1 ? roles[0] : "";
            return new AdminUserDto(account.MaTaiKhoan, person?.HoTen ?? account.TenDangNhap, account.Email, role, account.TrangThai, account.LyDoKhoa);
        }).ToList());
    }
    [HttpPut("users/{id:int}/lock")]
    public async Task<IActionResult> Lock(int id, LockAccountRequest request)
    {
        var account = await db.TaiKhoans.Include(x => x.NguoiDung).Include(x => x.TaiKhoan_VaiTros).ThenInclude(x => x.VaiTro).SingleOrDefaultAsync(x => x.MaTaiKhoan == id);
        if (account == null) return NotFound();
        if (await (from link in db.TaiKhoan_VaiTros
                   join role in db.VaiTros on link.MaVaiTro equals role.MaVaiTro
                   where link.MaTaiKhoan == id && role.TenVaiTro == Tv1Roles.Admin
                   select link).AnyAsync()) return Conflict("Không khóa tài khoản quản trị tại đây.");
        if (request.Locked && string.IsNullOrWhiteSpace(request.Reason)) return BadRequest("Cần lý do khóa.");
        var person = await db.NguoiDungs.SingleOrDefaultAsync(x => x.MaTaiKhoan == id);
        var user = person == null ? null : await db.Users.SingleOrDefaultAsync(x => x.MaNguoiDung == person.MaNguoiDung);
        if (user != null && await users.IsInRoleAsync(user, Tv1Roles.Admin)) return Conflict("Không khóa tài khoản quản trị tại đây.");
        account.TrangThai = !request.Locked; account.LyDoKhoa = request.Locked ? request.Reason : null;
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
        var expected = request.Revoke ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.ChoDuyet;
        if (teacher.TrangThaiDuyet != expected || (request.Revoke && request.Approve)) return Conflict("Trạng thái hồ sơ đã thay đổi.");
        if (!request.Approve && (string.IsNullOrWhiteSpace(request.Reason) || request.RetryAfter == null || request.RetryAfter <= DateTime.UtcNow)) return BadRequest("Cần lý do và thời điểm được nộp lại.");
        teacher.TrangThaiDuyet = request.Approve ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.TuChoi;
        teacher.NguoiDuyet = current.GetCurrentUserId();
        teacher.LyDoTuChoi = request.Approve ? null : request.Reason; teacher.NgayDuocThiLai = request.Approve ? null : request.RetryAfter;
        var subjects = await db.GiaoVien_MonHocs.Where(x => x.MaHoSoGiaoVien == id).ToListAsync();
        foreach (var subject in subjects)
        {
            if (request.Approve)
            {
                if (subject.TrangThaiDuyet == TrangThaiHoSoGiaoVien.ChoDuyet)
                    subject.TrangThaiDuyet = TrangThaiHoSoGiaoVien.DaDuyet;
            }
            else
            {
                subject.TrangThaiDuyet = TrangThaiHoSoGiaoVien.TuChoi;
            }
        }
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Conflict("Hồ sơ vừa được xử lý."); }
        await notifications.TaoThongBaoAsync(teacher.MaNguoiDung, "Kết quả duyệt hồ sơ", request.Approve ? "Hồ sơ đã được duyệt." : request.Revoke ? $"Đã thu hồi quyền dạy: {request.Reason}" : $"Hồ sơ bị từ chối: {request.Reason}");
        return NoContent();
    }
    [HttpPut("teachers/{id:int}/subjects/{subjectId:int}/review")]
    public async Task<IActionResult> ReviewSubject(int id, int subjectId, ReviewTeacherRequest request)
    {
        var teacher = await db.HoSoGiaoViens.FindAsync(id);
        var subject = await db.GiaoVien_MonHocs.FindAsync(id, subjectId);
        if (teacher == null || subject == null) return NotFound();
        if (teacher.TrangThaiDuyet != TrangThaiHoSoGiaoVien.DaDuyet) return Conflict("Hồ sơ giáo viên chưa được duyệt.");
        var expected = request.Revoke ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.ChoDuyet;
        if (subject.TrangThaiDuyet != expected || (request.Revoke && request.Approve)) return Conflict("Trạng thái môn dạy đã thay đổi.");
        if (request.Revoke && string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { message = "Cần lý do thu hồi môn dạy." });
        subject.TrangThaiDuyet = request.Approve ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.TuChoi;
        await db.SaveChangesAsync();
        await notifications.TaoThongBaoAsync(teacher.MaNguoiDung,"Kết quả duyệt môn dạy",request.Approve ? "Môn dạy đã được duyệt." : request.Revoke ? $"Đã thu hồi môn dạy: {request.Reason}" : "Môn dạy chưa được duyệt.");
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
