using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DONET_Academy.Backend.Services;

public sealed class AccountService(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
{
    public async Task<IdentityResult> RegisterAsync(RegisterRequest input)
    {
        if (input.Role is not (Tv1Roles.Student or Tv1Roles.Teacher) || input.Password != input.ConfirmPassword)
            return Fail("Vai trò hoặc mật khẩu xác nhận không hợp lệ.");
        if (input.Role == Tv1Roles.Student &&
            (!await db.KhoiLops.AnyAsync(x => x.MaKhoiLop == input.MaKhoiLop) ||
             !await db.ToHopMons.AnyAsync(x => x.MaToHopMon == input.MaToHopMon)))
            return Fail("Khối lớp hoặc tổ hợp môn không hợp lệ.");
        if (input.Role == Tv1Roles.Teacher &&
            (!await db.MonHocs.AnyAsync(x => x.MaMonHoc == input.MaMonHoc) ||
             string.IsNullOrWhiteSpace(input.BangCapChungChi) || !SafeUrl(input.UrlHoSo)))
            return Fail("Môn dạy, bằng cấp hoặc URL hồ sơ HTTPS không hợp lệ.");
        var email = input.Email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email) != null ||
            await db.TaiKhoans.AnyAsync(x => x.Email == email))
            return Fail("Không thể đăng ký email này.");
        var role = await db.VaiTros.SingleAsync(x => x.TenVaiTro == input.Role);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        var account = new TaiKhoan { Email = email, TenDangNhap = email, MatKhauHash = "IDENTITY_MANAGED" };
        account.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro { TaiKhoan = account, VaiTro = role });
        var person = new NguoiDung { TaiKhoan = account, HoTen = input.HoTen.Trim(), SoDienThoai = input.SoDienThoai };
        if (input.Role == Tv1Roles.Student)
        {
            person.HoSoHocSinh = new HoSoHocSinh { MaKhoiLop = input.MaKhoiLop };
            person.HoSoHocSinh.HocSinh_ToHops.Add(new HocSinh_ToHop { MaToHopMon = input.MaToHopMon!.Value });
        }
        else
        {
            person.HoSoGiaoVien = new HoSoGiaoVien { BangCapChungChi = input.BangCapChungChi, UrlHoSo = input.UrlHoSo, GioiThieu = input.GioiThieu };
            person.HoSoGiaoVien.GiaoVien_MonHocs.Add(new GiaoVien_MonHoc { MaMonHoc = input.MaMonHoc!.Value, TrinhDo = input.BangCapChungChi });
        }
        var user = new ApplicationUser { UserName = email, Email = email, PhoneNumber = input.SoDienThoai, HoTen = person.HoTen, NguoiDung = person, LockoutEnabled = true };
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded) return result;
        result = await users.AddToRoleAsync(user, input.Role);
        if (!result.Succeeded)
        {
            if (transaction == null)
            {
                await users.DeleteAsync(user);
                db.TaiKhoans.Remove(account);
                await db.SaveChangesAsync();
            }
            return result;
        }
        if (transaction != null) await transaction.CommitAsync();
        return IdentityResult.Success;
    }

    public async Task<ClaimsPrincipal?> LoginAsync(LoginRequest input)
    {
        var name = input.Username.Trim();
        var user = await users.FindByEmailAsync(name) ?? await users.FindByNameAsync(name);
        if (user == null)
        {
            var matches = await users.Users.Where(x => x.PhoneNumber == name).Take(2).ToListAsync();
            if (matches.Count == 1) user = matches[0];
        }
        if (user == null || input.Role is not (Tv1Roles.Student or Tv1Roles.Teacher or Tv1Roles.Admin)) return null;
        var person = await LoadPersonAsync(user);
        if (person?.TaiKhoan?.TrangThai != true || !await users.IsInRoleAsync(user, input.Role)) return null;
        var check = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
        if (!check.Succeeded) return null;
        var principal = await signIn.CreateUserPrincipalAsync(user);
        var identity = (ClaimsIdentity)principal.Identity!;
        identity.AddClaim(new Claim("donet:user", person.MaNguoiDung.ToString()));
        if (person.HoSoHocSinh != null) identity.AddClaim(new Claim("donet:student", person.HoSoHocSinh.MaHoSoHocSinh.ToString()));
        if (person.HoSoGiaoVien != null) identity.AddClaim(new Claim("donet:teacher", person.HoSoGiaoVien.MaHoSoGiaoVien.ToString()));
        return principal;
    }

    public Task<NguoiDung?> LoadPersonAsync(ApplicationUser user) => db.NguoiDungs
        .Include(x => x.TaiKhoan).Include(x => x.HoSoHocSinh).Include(x => x.HoSoGiaoVien)
        .SingleOrDefaultAsync(x => x.MaNguoiDung == user.MaNguoiDung);
    public static bool SafeUrl(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo);
    private static IdentityResult Fail(string message) => IdentityResult.Failed(new IdentityError { Description = message });
}
