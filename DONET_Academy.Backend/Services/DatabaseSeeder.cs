using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Services;

public static class DatabaseSeeder
{
    public static async Task InitializeAsync(IServiceProvider provider, IConfiguration config, bool development)
    {
        var db = provider.GetRequiredService<ApplicationDbContext>();
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = provider.GetRequiredService<RoleManager<ApplicationRole>>();
        if (!db.Database.IsRelational())
            await db.Database.EnsureCreatedAsync();
        else
        {
            if (!db.Database.GetMigrations().Any())
                throw new InvalidOperationException("Chưa có migration. Chạy scripts/New-P3Migration.ps1 trước khi dùng SQL Server.");
            if (config.GetValue<bool>("Tv1:CreateSchema"))
            {
                if (!development) throw new InvalidOperationException("Production: áp dụng migration đã review trước khi khởi động.");
                // Never migrate an old EnsureCreated database over existing tables.
                if (await db.Database.CanConnectAsync() && !(await db.Database.GetAppliedMigrationsAsync()).Any())
                {
                    await db.Database.OpenConnectionAsync();
                    try
                    {
                        await using var cmd = db.Database.GetDbConnection().CreateCommand();
                        cmd.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0 AND name <> '__EFMigrationsHistory'";
                        if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0)
                            throw new InvalidOperationException("Database cũ chưa có lịch sử migration. Sao lưu và dùng database mới (DONET_Academy_V2_DB); không xóa dữ liệu cũ.");
                    }
                    finally { await db.Database.CloseConnectionAsync(); }
                }
                await db.Database.MigrateAsync();
            }
            else if ((await db.Database.GetPendingMigrationsAsync()).Any())
                throw new InvalidOperationException("Database chưa được cập nhật migration.");
        }

        await using var seedTransaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable) : null;
        ReferenceDataSeeder.Seed(db);
        if (development && config.GetValue<bool>("Tv1:SeedDemo"))
        {
            DevDemoDataSeeder.Seed(db);
            if (!await db.GoiPremiums.AnyAsync())
            {
                db.GoiPremiums.AddRange(
                    new GoiPremium { TenGoi="Premium 30 ngày", GiaThang=99000, SoNgay=30, MoTa="Gói hội viên tháng (dữ liệu demo)." },
                    new GoiPremium { TenGoi="Premium 90 ngày", GiaThang=249000, SoNgay=90, MoTa="Gói hội viên 3 tháng (dữ liệu demo)." });
                await db.SaveChangesAsync();
            }
        }
        foreach (var name in new[] { AppRoles.Student, AppRoles.Teacher, AppRoles.Admin })
        {
            if (!await roles.RoleExistsAsync(name)) Ensure(await roles.CreateAsync(new ApplicationRole { Name = name }));
            if (!await db.VaiTros.AnyAsync(x => x.TenVaiTro == name)) db.VaiTros.Add(new VaiTro { TenVaiTro = name });
        }
        await db.SaveChangesAsync();
        // No default passwords. Demo accounts are development-only.
        var adminEmail = config["Tv1:AdminEmail"];
        var adminPassword = config["Tv1:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword) && await users.FindByEmailAsync(adminEmail) == null)
        {
            adminEmail = adminEmail.Trim().ToLowerInvariant();
            var role = await db.VaiTros.SingleAsync(x => x.TenVaiTro == AppRoles.Admin);
            var account = await db.TaiKhoans.Include(x => x.NguoiDung).SingleOrDefaultAsync(x => x.Email == adminEmail);
            if (account != null && !await db.TaiKhoan_VaiTros.AnyAsync(x => x.MaTaiKhoan == account.MaTaiKhoan && x.MaVaiTro == role.MaVaiTro))
                throw new InvalidOperationException("Email admin trùng tài khoản không phải quản trị.");
            if (account == null)
            {
                account = new TaiKhoan { TenDangNhap = adminEmail, Email = adminEmail, MatKhauHash = "IDENTITY_MANAGED" };
                account.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro { VaiTro = role });
                account.NguoiDung = new NguoiDung { HoTen = "Quản trị viên" };
            }
            var user = new ApplicationUser { UserName = adminEmail, Email = adminEmail, HoTen = "Quản trị viên", NguoiDung = account.NguoiDung ?? throw new InvalidOperationException("Thiếu hồ sơ admin"), LockoutEnabled = true, EmailConfirmed = true };
            Ensure(await users.CreateAsync(user, adminPassword));
            Ensure(await users.AddToRoleAsync(user, AppRoles.Admin));
        }
        if (development && config.GetValue<bool>("Tv1:SeedDemo") && !string.IsNullOrWhiteSpace(config["Tv1:DemoPassword"]))
        {
            foreach (var email in new[] { "an.student@donet.academy", "binh.teacher@donet.academy" })
            {
                if (await users.FindByEmailAsync(email) != null) continue;
                var account = await db.TaiKhoans.Include(x => x.NguoiDung).SingleOrDefaultAsync(x => x.Email == email);
                if (account?.NguoiDung == null) continue;
                var role = email.Contains(".student") ? AppRoles.Student : AppRoles.Teacher;
                var user = new ApplicationUser { UserName = email, Email = email, NguoiDung = account.NguoiDung, HoTen = account.NguoiDung.HoTen, LockoutEnabled = true, EmailConfirmed = true };
                Ensure(await users.CreateAsync(user, config["Tv1:DemoPassword"]!));
                Ensure(await users.AddToRoleAsync(user, role));
            }
        }
        if (seedTransaction != null) await seedTransaction.CommitAsync();
    }
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
