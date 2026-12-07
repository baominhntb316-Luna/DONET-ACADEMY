using DONET_Academy.Backend.Services;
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

[ApiController, Route("api/profiles"), Authorize]
public sealed class ProfilesController(ApplicationDbContext db, ICurrentUserService current) : ControllerBase
{
    [HttpGet("options"), AllowAnonymous]
    public async Task<RegistrationOptionsDto> Options() => new(
        await db.KhoiLops.OrderBy(x => x.ThuTu).Select(x => new LookupDto(x.MaKhoiLop, x.TenKhoi)).ToListAsync(),
        await db.ToHopMons.Where(x => x.TrangThai && x.Loai == DONET_Academy.Core.Enums.LoaiToHop.MacDinh).Select(x => new LookupDto(x.MaToHopMon, x.TenToHop)).ToListAsync(), // TV2: ẩn tổ hợp tự tạo của học sinh khác
        await db.MonHocs.Where(x => x.TrangThai).Select(x => new LookupDto(x.MaMonHoc, x.TenMonHoc)).ToListAsync());
    [HttpGet("me")]
    public async Task<IActionResult> Get()
    {
        var p = await db.NguoiDungs.FindAsync(current.GetCurrentUserId());
        return p == null ? NotFound() : Ok(new ProfileDto(p.HoTen, p.SoDienThoai, p.DiaChi, p.AnhDaiDien, p.NgaySinh, p.GioiTinh, p.Timezone));
    }
    [HttpPut("me")]
    public async Task<IActionResult> Update(ProfileDto request)
    {
        if (string.IsNullOrWhiteSpace(request.HoTen) || request.HoTen.Length > 150 ||
            (request.SoDienThoai != null && (request.SoDienThoai.Length > 20 ||
                !new System.ComponentModel.DataAnnotations.PhoneAttribute().IsValid(request.SoDienThoai) ||
                request.SoDienThoai.Count(char.IsDigit) < 7)) || request.DiaChi?.Length > 250 || request.GioiTinh?.Length > 10 ||
            string.IsNullOrWhiteSpace(request.Timezone) || request.Timezone.Length > 100 || !TimeZoneInfo.TryFindSystemTimeZoneById(request.Timezone, out _) || request.AnhDaiDien?.Length > 500 ||
            request.NgaySinh > DateTime.UtcNow.Date) return BadRequest("Hồ sơ không hợp lệ.");
        var p = await db.NguoiDungs.FindAsync(current.GetCurrentUserId());
        if (p == null) return NotFound();
        if (request.AnhDaiDien != null && !AccountService.SafeUrl(request.AnhDaiDien) &&
            !(p.AnhDaiDien == request.AnhDaiDien && request.AnhDaiDien.StartsWith("/images/", StringComparison.Ordinal)))
            return BadRequest("Ảnh đại diện mới phải là URL HTTPS.");
        p.HoTen = request.HoTen.Trim(); p.SoDienThoai = request.SoDienThoai; p.DiaChi = request.DiaChi;
        p.NgaySinh = request.NgaySinh; p.GioiTinh = request.GioiTinh; p.AnhDaiDien = request.AnhDaiDien; p.Timezone = request.Timezone;
        var identity = await db.Users.SingleAsync(x => x.MaNguoiDung == p.MaNguoiDung);
        identity.HoTen = p.HoTen; identity.PhoneNumber = p.SoDienThoai;
        await db.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("study"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<StudyHistoryDto> Study(CancellationToken ct) =>
        await StudentStudyHistory.ReadAsync(db, current.GetCurrentStudentId(), ct);

    [HttpGet("teacher/status"), Authorize(Roles = Tv1Roles.Teacher)]
    public async Task<IActionResult> GetTeacherProfileStatus()
    {
        var id=current.GetCurrentTeacherId();
        var p=await db.HoSoGiaoViens.Include(x=>x.GiaoVien_MonHocs).ThenInclude(x=>x.MonHoc).SingleOrDefaultAsync(x=>x.MaHoSoGiaoVien==id);
        if(p==null) return NotFound();
        return Ok(new TeacherProfileStatusDto(p.TrangThaiDuyet.ToString(),p.BangCapChungChi,p.UrlHoSo,p.GioiThieu,p.LyDoTuChoi,p.NgayDuocThiLai,
            CanSubmitProfile(p),
            p.GiaoVien_MonHocs.Select(s=>new SubjectReviewDto(s.MaMonHoc,s.MonHoc!.TenMonHoc,s.TrangThaiDuyet.ToString(),s.TrinhDo)).ToArray()));
    }
    private static bool CanSubmitProfile(HoSoGiaoVien teacher) =>
        (teacher.TrangThaiDuyet == TrangThaiHoSoGiaoVien.ChoDuyet && string.IsNullOrEmpty(teacher.BangCapChungChi)) ||
        (teacher.TrangThaiDuyet == TrangThaiHoSoGiaoVien.TuChoi && !(teacher.NgayDuocThiLai > DateTime.UtcNow));

    [HttpPost("teacher/resubmit"), Authorize(Roles = Tv1Roles.Teacher)]
    public async Task<IActionResult> Resubmit(TeacherProfileRequest request)
    {
        if (!AccountService.SafeUrl(request.UrlHoSo)) return BadRequest("URL hồ sơ phải là HTTPS.");
        var p = await db.HoSoGiaoViens.FindAsync(current.GetCurrentTeacherId());
        if (p == null) return NotFound();
        if (!CanSubmitProfile(p)) return Conflict("Chưa thể nộp lại hồ sơ.");
        p.BangCapChungChi = request.BangCapChungChi; p.UrlHoSo = request.UrlHoSo; p.GioiThieu = request.GioiThieu;
        p.TrangThaiDuyet = TrangThaiHoSoGiaoVien.ChoDuyet; p.LyDoTuChoi = null; p.NgayDuocThiLai = null; p.NguoiDuyet = null;
        if (!db.Database.IsRelational()) p.RowVersion = Guid.NewGuid().ToByteArray();
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Conflict("Hồ sơ vừa thay đổi."); }
        return NoContent();
    }
    [HttpPost("teacher/subjects"), Authorize(Roles = Tv1Roles.Teacher)]
    public async Task<IActionResult> AddSubject(TeacherSubjectRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TrinhDo) || !await db.MonHocs.AnyAsync(x => x.MaMonHoc == request.MaMonHoc) || request.GiaTienMoiGio != decimal.Truncate(request.GiaTienMoiGio)) return BadRequest();
        int teacher = current.GetCurrentTeacherId();
        var existing = await db.GiaoVien_MonHocs.FindAsync(teacher, request.MaMonHoc);
        if (existing != null)
        {
            if (existing.TrangThaiDuyet != TrangThaiHoSoGiaoVien.TuChoi) return Conflict("Môn đã đăng ký.");
            existing.TrinhDo = request.TrinhDo.Trim();
            existing.GiaTienMoiGio = request.GiaTienMoiGio;
            existing.TrangThaiDuyet = TrangThaiHoSoGiaoVien.ChoDuyet;
            await db.SaveChangesAsync();
            return NoContent();
        }
        db.GiaoVien_MonHocs.Add(new GiaoVien_MonHoc { MaHoSoGiaoVien = teacher, MaMonHoc = request.MaMonHoc, TrinhDo = request.TrinhDo.Trim(), GiaTienMoiGio = request.GiaTienMoiGio });
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Conflict("Môn vừa được đăng ký."); }
        return StatusCode(201);
    }
    [HttpGet("following"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Following()
    {
        int id = current.GetCurrentStudentId();
        return Ok(await db.TheoDois.Where(x => x.MaHoSoHocSinh == id).Select(x => new LookupDto(x.MaHoSoGiaoVien, x.HoSoGiaoVien!.NguoiDung!.HoTen)).ToListAsync());
    }
    [HttpGet("teachers"), AllowAnonymous]
    public async Task<IActionResult> Teachers() => Ok(await db.HoSoGiaoViens.Where(x => x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet && x.NguoiDung!.TaiKhoan!.TrangThai).Select(x => new LookupDto(x.MaHoSoGiaoVien, x.NguoiDung!.HoTen)).ToListAsync());
    [HttpPut("following/{teacherId:int}"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Follow(int teacherId)
    {
        int id = current.GetCurrentStudentId();
        if (!await db.HoSoGiaoViens.AnyAsync(x => x.MaHoSoGiaoVien == teacherId && x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet && x.NguoiDung!.TaiKhoan!.TrangThai)) return NotFound();
        if (await db.TheoDois.FindAsync(id, teacherId) != null) return NoContent();
        db.TheoDois.Add(new TheoDoi { MaHoSoHocSinh = id, MaHoSoGiaoVien = teacherId });
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Conflict("Thao tác đồng thời, vui lòng tải lại."); }
        return NoContent();
    }
    [HttpDelete("following/{teacherId:int}"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Unfollow(int teacherId)
    {
        var follow = await db.TheoDois.FindAsync(current.GetCurrentStudentId(), teacherId);
        if (follow != null) { db.TheoDois.Remove(follow); await db.SaveChangesAsync(); }
        return NoContent();
    }
}
