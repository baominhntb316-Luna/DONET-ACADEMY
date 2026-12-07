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
        if (string.IsNullOrWhiteSpace(input.HoTen) || input.Email.Trim().Length > 100 || input.Role is not (AppRoles.Student or AppRoles.Teacher) || input.Password != input.ConfirmPassword)
            return Fail("Vai trò hoặc mật khẩu xác nhận không hợp lệ.");
        if (input.Role == AppRoles.Student &&
            (!await db.KhoiLops.AnyAsync(x => x.MaKhoiLop == input.MaKhoiLop) ||
             !await db.ToHopMons.AnyAsync(x => x.MaToHopMon == input.MaToHopMon && x.TrangThai && x.Loai == DONET_Academy.Core.Enums.LoaiToHop.MacDinh))) // TV2: chỉ tổ hợp mặc định
            return Fail("Khối lớp hoặc tổ hợp môn không hợp lệ.");
        if (input.Role == AppRoles.Teacher &&
            (!await db.MonHocs.AnyAsync(x => x.MaMonHoc == input.MaMonHoc && x.TrangThai) ||
             string.IsNullOrWhiteSpace(input.BangCapChungChi) || !SafeUrl(input.UrlHoSo)))
            return Fail("Môn dạy, bằng cấp hoặc URL hồ sơ HTTPS không hợp lệ.");
        var email = input.Email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email) != null ||
            await db.TaiKhoans.AnyAsync(x => x.Email == email))
            return Fail("Không thể đăng ký email này.");
        var role = await db.VaiTros.SingleAsync(x => x.TenVaiTro == input.Role);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        // Identity validates and hashes the password before creating the domain profile.
        // Persist principal IDs before adding composite-key join rows (important for InMemory too).
        var user = new ApplicationUser { UserName=email, Email=email, PhoneNumber=input.SoDienThoai, HoTen=input.HoTen.Trim(), LockoutEnabled=true };
        var result = await users.CreateAsync(user,input.Password);
        if (!result.Succeeded) return result;
        TaiKhoan? account = null;
        try
        {
            result = await users.AddToRoleAsync(user,input.Role);
            if (!result.Succeeded)
            {
                if (transaction == null) await users.DeleteAsync(user);
                return result;
            }
            account = new TaiKhoan { Email=email, TenDangNhap=email, MatKhauHash="IDENTITY_MANAGED" };
            db.TaiKhoans.Add(account);
            await db.SaveChangesAsync();
            var person = new NguoiDung { MaTaiKhoan=account.MaTaiKhoan, HoTen=input.HoTen.Trim(), SoDienThoai=input.SoDienThoai };
            db.NguoiDungs.Add(person);
            await db.SaveChangesAsync();
            db.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro { MaTaiKhoan=account.MaTaiKhoan, MaVaiTro=role.MaVaiTro });
            if (input.Role == AppRoles.Student)
            {
                var initialLevel = await db.CapDos.Where(x => x.DiemXPToiThieu <= 0).OrderByDescending(x => x.DiemXPToiThieu).Select(x => (int?)x.MaCapDo).FirstOrDefaultAsync();
                var student = new HoSoHocSinh { MaNguoiDung=person.MaNguoiDung, MaKhoiLop=input.MaKhoiLop, MaCapDo=initialLevel };
                db.HoSoHocSinhs.Add(student);
                await db.SaveChangesAsync();
                db.HocSinh_ToHops.Add(new HocSinh_ToHop { MaHoSoHocSinh=student.MaHoSoHocSinh, MaToHopMon=input.MaToHopMon!.Value, LaToHopChinh=true }); // TV2: tổ hợp đăng ký là tổ hợp chính
            }
            else
            {
                var teacher = new HoSoGiaoVien { MaNguoiDung=person.MaNguoiDung, BangCapChungChi=input.BangCapChungChi, UrlHoSo=input.UrlHoSo, GioiThieu=input.GioiThieu };
                db.HoSoGiaoViens.Add(teacher);
                await db.SaveChangesAsync();
                db.GiaoVien_MonHocs.Add(new GiaoVien_MonHoc { MaHoSoGiaoVien=teacher.MaHoSoGiaoVien, MaMonHoc=input.MaMonHoc!.Value, TrinhDo=input.BangCapChungChi!.Length > 150 ? input.BangCapChungChi[..150] : input.BangCapChungChi });
            }
            await db.SaveChangesAsync();
            user.MaNguoiDung=person.MaNguoiDung;
            result = await users.UpdateAsync(user);
            if (!result.Succeeded) throw new InvalidOperationException("Không thể liên kết tài khoản với hồ sơ.");
            if (transaction != null) await transaction.CommitAsync();
            return IdentityResult.Success;
        }
        catch
        {
            // SQL rolls back all writes; InMemory has no transactions, so best-effort cleanup.
            if (transaction == null)
            {
                db.ChangeTracker.Clear();
                var savedUser=await users.FindByIdAsync(user.Id.ToString());
                if(savedUser!=null) await users.DeleteAsync(savedUser);
                if(account!=null)
                {
                    var saved=await db.TaiKhoans.FindAsync(account.MaTaiKhoan);
                    if(saved!=null){db.TaiKhoans.Remove(saved);await db.SaveChangesAsync();}
                }
            }
            throw;
        }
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
        if (user == null || input.Role is not (AppRoles.Student or AppRoles.Teacher or AppRoles.Admin)) return null;
        var person = await LoadPersonAsync(user);
        if (person?.TaiKhoan?.TrangThai != true || !await users.IsInRoleAsync(user, input.Role)) return null;
        var check = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
        if (!check.Succeeded) return null;
        var principal = await signIn.CreateUserPrincipalAsync(user);
        var identity = (ClaimsIdentity)principal.Identity!;
        // A multi-role account signs in to one portal at a time.
        var assignedClaims = identity.FindAll(identity.RoleClaimType).ToArray();
        foreach (var claim in assignedClaims)
            identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(identity.RoleClaimType, input.Role));
        foreach (var claim in assignedClaims.Where(c => c.Value is not (AppRoles.Student or AppRoles.Teacher or AppRoles.Admin)))
            identity.AddClaim(claim);
        identity.AddClaim(new Claim("donet:user", person.MaNguoiDung.ToString()));
        if (input.Role == AppRoles.Student && person.HoSoHocSinh != null) identity.AddClaim(new Claim("donet:student", person.HoSoHocSinh.MaHoSoHocSinh.ToString()));
        if (input.Role == AppRoles.Teacher && person.HoSoGiaoVien != null) identity.AddClaim(new Claim("donet:teacher", person.HoSoGiaoVien.MaHoSoGiaoVien.ToString()));
        return principal;
    }

    public Task<NguoiDung?> LoadPersonAsync(ApplicationUser user) => db.NguoiDungs
        .Include(x => x.TaiKhoan).Include(x => x.HoSoHocSinh).Include(x => x.HoSoGiaoVien)
        .SingleOrDefaultAsync(x => x.MaNguoiDung == user.MaNguoiDung);
    public static bool SafeUrl(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo);
    private static IdentityResult Fail(string message) => IdentityResult.Failed(new IdentityError { Description = message });
}
