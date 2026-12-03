using System.Data;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Services;

public sealed class PremiumService(ApplicationDbContext db, IPremiumWalletService wallet, INotificationService notifications, ILogger<PremiumService> logger)
{
    // InMemory chỉ dùng demo một process. SQL Server dùng transaction và RowVersion.
    private static readonly SemaphoreSlim DemoLock = new(1, 1);

    public async Task<PremiumStatusDto?> GetPremiumStatusAsync(int studentId, CancellationToken ct)
    {
        var student = await db.HoSoHocSinhs.Include(x => x.GoiPremium).SingleOrDefaultAsync(x => x.MaHoSoHocSinh == studentId, ct);
        if (student == null) return null;
        var balance = await GetBalanceAsync(student.MaNguoiDung, ct);
        return new(student.MaGoiPremium, student.GoiPremium?.TenGoi, student.NgayHetHanPremium,
            student.NgayHetHanPremium > DateTime.UtcNow, balance);
    }

    public async Task<PremiumPurchaseDto?> PurchasePremiumAsync(int studentId, PremiumPurchaseRequest request, CancellationToken ct)
    {
        if (request.RequestId == Guid.Empty) throw new PremiumWalletException("Thiếu mã yêu cầu.");
        bool demo = !db.Database.IsRelational();
        if (demo) await DemoLock.WaitAsync(ct);
        try
        {
            await using var tx = demo ? null : await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var package = await db.GoiPremiums.FindAsync([request.PackageId], ct);
            var student = await db.HoSoHocSinhs.FindAsync([studentId], ct);
            if (package == null || student == null) return null;
            if (package.GiaThang <= 0 || package.GiaThang != decimal.Truncate(package.GiaThang) || package.SoNgay <= 0 || package.SoNgay > 3660)
                throw new PremiumWalletException("Gói Premium không hợp lệ.");
            var applied = await wallet.TruTienMuaPremiumAsync(studentId, package.MaGoiPremium, package.GiaThang, request.RequestId, ct);
            if (applied)
            {
                var now = DateTime.UtcNow;
                // Không đổi gói đang hiệu lực để tránh chuyển ngày của gói rẻ sang gói đắt.
                if (student.NgayHetHanPremium > now && student.MaGoiPremium != package.MaGoiPremium)
                    throw new PremiumWalletException("Bạn đang có gói khác còn hạn. Hãy gia hạn đúng gói hoặc chờ hết hạn.");
                student.MaGoiPremium = package.MaGoiPremium;
                student.NgayHetHanPremium = (student.NgayHetHanPremium > now ? student.NgayHetHanPremium.Value : now).AddDays(package.SoNgay);
                if (demo) student.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();
                await db.SaveChangesAsync(ct);
            }
            if (tx != null) await tx.CommitAsync(ct);
            var balance = await GetBalanceAsync(student.MaNguoiDung, ct);
            if (applied)
            {
                try { await notifications.TaoThongBaoAsync(student.MaNguoiDung, "Đăng ký Premium thành công", $"Gói {package.TenGoi} có hiệu lực đến {student.NgayHetHanPremium:dd/MM/yyyy} (UTC)."); }
                catch (Exception ex) { logger.LogWarning(ex, "Premium committed; notification could not be delivered."); }
            }
            return new(student.NgayHetHanPremium, !applied, balance);
        }
        finally
        {
            if (demo) DemoLock.Release();
        }
    }

    private async Task<decimal> GetBalanceAsync(int userId, CancellationToken ct) =>
        await db.ViTiens.Where(x => x.MaNguoiDung == userId).Select(x => (decimal?)x.SoDuKhaDung).SingleOrDefaultAsync(ct) ?? 0m;
}
