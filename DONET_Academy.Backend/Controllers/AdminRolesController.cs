using System.Security.Cryptography;
using System.Text;
using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class AdminRolesController(ApplicationDbContext db, ICurrentUserService current) : ControllerBase
{
    // Expose a comparison value for the admin screen, never the underlying authentication stamp.
    private static string Version(ApplicationUser user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.SecurityStamp ?? "")));

    [HttpGet("roles")]
    public async Task<IActionResult> Roles(CancellationToken ct) => Ok(await db.VaiTros
        .OrderBy(r => r.TenVaiTro).Select(r => new AdminRoleDto(r.TenVaiTro, r.MoTa)).ToListAsync(ct));

    private static bool IsPortal(string name) => name is Tv1Roles.Student or Tv1Roles.Teacher or Tv1Roles.Admin;

    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole(AdminRoleDto request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^[\p{L}][\p{L}\p{N}_-]{0,49}$") || request.Description?.Length > 250)
            return BadRequest("Tên vai trò phải bắt đầu bằng chữ và có tối đa 50 ký tự.");
        var normalized = name.ToUpperInvariant();
        if (await db.Roles.AnyAsync(r => r.NormalizedName == normalized, ct)) return Conflict("Vai trò đã tồn tại.");
        db.Roles.Add(new ApplicationRole { Name = name, NormalizedName = normalized, MoTa = request.Description?.Trim() });
        db.VaiTros.Add(new VaiTro { TenVaiTro = name, MoTa = request.Description?.Trim() });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict("Không thể tạo vai trò. Tải lại danh mục."); }
        return StatusCode(201);
    }

    [HttpDelete("roles/{name}")]
    public async Task<IActionResult> DeleteRole(string name, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct) : null;
        var domain = await db.VaiTros.SingleOrDefaultAsync(r => r.TenVaiTro == name, ct);
        var identity = await db.Roles.SingleOrDefaultAsync(r => r.Name == name, ct);
        if (domain == null || identity == null) return NotFound();
        if (IsPortal(domain.TenVaiTro)) return Conflict("Vai trò cổng đăng nhập đang được hệ thống sử dụng.");
        if (await db.UserRoles.AnyAsync(r => r.RoleId == identity.Id, ct) ||
            await db.TaiKhoan_VaiTros.AnyAsync(r => r.MaVaiTro == domain.MaVaiTro, ct))
            return Conflict("Vai trò đang được gán cho tài khoản.");
        db.Roles.Remove(identity);
        db.VaiTros.Remove(domain);
        await db.SaveChangesAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPut("roles/{name}")]
    public async Task<IActionResult> UpdateRole(string name, UpdateRoleDescription request, CancellationToken ct)
    {
        var role = await db.VaiTros.SingleOrDefaultAsync(r => r.TenVaiTro == name, ct);
        var identity = await db.Roles.SingleOrDefaultAsync(r => r.Name == name, ct);
        if (role == null || identity == null) return NotFound();
        role.MoTa = identity.MoTa = request.Description?.Trim();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("users/{accountId:int}")]
    public async Task<IActionResult> Details(int accountId, CancellationToken ct)
    {
        var person = await db.NguoiDungs.AsNoTracking().Include(x => x.TaiKhoan)
            .Include(x => x.HoSoHocSinh).ThenInclude(x => x!.GoiPremium)
            .Include(x => x.HoSoHocSinh).ThenInclude(x => x!.CapDo)
            .Include(x => x.HoSoGiaoVien).Include(x => x.ViTien)
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == accountId, ct);
        if (person?.TaiKhoan == null) return NotFound();
        var user = await db.Users.SingleOrDefaultAsync(u => u.MaNguoiDung == person.MaNguoiDung, ct);
        var roles = user == null ? await db.TaiKhoan_VaiTros.Where(x => x.MaTaiKhoan == accountId)
            .Select(x => x.VaiTro!.TenVaiTro).ToArrayAsync(ct) :
            await (from link in db.UserRoles join r in db.Roles on link.RoleId equals r.Id
                   where link.UserId == user.Id select r.Name!).ToArrayAsync(ct);
        var student = person.HoSoHocSinh;
        var study = student == null ? null : await StudentStudyHistory.ReadAsync(db, student.MaHoSoHocSinh, ct);
        return Ok(new AdminAccountDetails(accountId, person.HoTen, person.TaiKhoan.Email, user?.EmailConfirmed,
            person.Timezone, student?.MaHoSoHocSinh, person.HoSoGiaoVien?.MaHoSoGiaoVien, person.ViTien?.MaViTien,
            person.ViTien?.SoDuKhaDung, roles, user == null ? null : Version(user), study, student?.GoiPremium?.TenGoi,
            student?.NgayHetHanPremium, student?.DiemXP, student?.CapDo?.TenCapDo));
    }

    [HttpPut("users/{accountId:int}/role")]
    public async Task<IActionResult> ChangeRole(int accountId, AccountRoleChange change, CancellationToken ct)
    {
        var person = await db.NguoiDungs.Include(x => x.HoSoHocSinh).Include(x => x.HoSoGiaoVien)
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == accountId, ct);
        if (person == null) return NotFound();
        var user = await db.Users.SingleOrDefaultAsync(x => x.MaNguoiDung == person.MaNguoiDung, ct);
        if (user == null) return Conflict("Tài khoản chưa liên kết hệ thống xác thực.");
        if (Version(user) != change.Version) return Conflict("Quyền hoặc phiên đã thay đổi. Tải lại tài khoản.");
        var domainRole = await db.VaiTros.SingleOrDefaultAsync(x => x.TenVaiTro == change.Role, ct);
        var role = await db.Roles.SingleOrDefaultAsync(x => x.Name == change.Role, ct);
        if (domainRole == null || role == null) return BadRequest("Vai trò không hợp lệ.");

        var assigned = await db.UserRoles.Where(x => x.UserId == user.Id).ToListAsync(ct);
        var membership = assigned.SingleOrDefault(x => x.RoleId == role.Id);
        var domainLink = await db.TaiKhoan_VaiTros.FindAsync([accountId, domainRole.MaVaiTro], ct);
        if (change.Grant)
        {
            if (membership != null && domainLink != null) return NoContent();
            if (domainRole.TenVaiTro == Tv1Roles.Student && person.HoSoHocSinh == null)
            {
                if (!await db.KhoiLops.AnyAsync(x => x.MaKhoiLop == change.GradeId, ct)) return BadRequest("Hãy chọn khối lớp.");
                var level = await db.CapDos.Where(x => x.DiemXPToiThieu <= 0)
                    .OrderByDescending(x => x.DiemXPToiThieu).Select(x => (int?)x.MaCapDo).FirstOrDefaultAsync(ct);
                db.HoSoHocSinhs.Add(new HoSoHocSinh { MaNguoiDung = person.MaNguoiDung, MaKhoiLop = change.GradeId, MaCapDo = level });
            }
            if (domainRole.TenVaiTro == Tv1Roles.Teacher && person.HoSoGiaoVien == null)
                db.HoSoGiaoViens.Add(new HoSoGiaoVien { MaNguoiDung = person.MaNguoiDung });
            if (membership == null) db.UserRoles.Add(new IdentityUserRole<int> { UserId = user.Id, RoleId = role.Id });
            if (domainLink == null) db.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro { MaTaiKhoan = accountId, MaVaiTro = domainRole.MaVaiTro });
        }
        else
        {
            if (membership == null && domainLink == null) return NoContent();
            if (domainRole.TenVaiTro == Tv1Roles.Admin && person.MaNguoiDung == current.GetCurrentUserId())
                return Conflict("Không thể tự gỡ quyền quản trị.");
            var otherRoles = assigned.Where(r => r.RoleId != role.Id).Select(r => r.RoleId).ToArray();
            if (membership != null && IsPortal(domainRole.TenVaiTro) &&
                !await db.Roles.AnyAsync(r => otherRoles.Contains(r.Id) &&
                    (r.Name == Tv1Roles.Student || r.Name == Tv1Roles.Teacher || r.Name == Tv1Roles.Admin), ct))
                return Conflict("Tài khoản cần ít nhất một vai trò đăng nhập.");
            if (domainRole.TenVaiTro == Tv1Roles.Teacher && person.HoSoGiaoVien?.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet)
                return Conflict("Thu hồi quyền dạy trong mục Duyệt hồ sơ để xử lý các lịch đã đặt trước khi gỡ vai trò.");
            if (membership != null) db.UserRoles.Remove(membership);
            if (domainLink != null) db.TaiKhoan_VaiTros.Remove(domainLink);
        }

        // Changing membership must also invalidate any outstanding review of this profile.
        if (domainRole.TenVaiTro == Tv1Roles.Teacher && person.HoSoGiaoVien is { } teacher &&
            db.Entry(teacher).State != EntityState.Added)
        {
            db.Entry(teacher).Property(x => x.TrangThaiDuyet).IsModified = true;
            if (!db.Database.IsRelational()) teacher.RowVersion = Guid.NewGuid().ToByteArray();
        }
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        // One atomic save updates Identity, the domain join and any new profile together.
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict("Không thể lưu thay đổi quyền. Tải lại tài khoản."); }
        return NoContent();
    }
}
