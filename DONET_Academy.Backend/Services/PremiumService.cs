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
        var student = await db.HoSoHocSinhs.AsNoTracking().SingleOrDefaultAsync(x => x.MaHoSoHocSinh == studentId, ct);
        if (student == null) return null;
        var balance = await GetBalanceAsync(student.MaNguoiDung, ct);
        var packageName = await db.GoiPremiums.Where(x => x.MaGoiPremium == student.MaGoiPremium).Select(x => x.TenGoi).SingleOrDefaultAsync(ct);
        return new(student.MaGoiPremium, packageName, student.NgayHetHanPremium,
            student.MaGoiPremium.HasValue && student.NgayHetHanPremium > DateTime.UtcNow, balance);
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
                // Gia hạn cùng gói giữ ngày còn lại; đổi gói bắt đầu kỳ mới.
                bool active = student.MaGoiPremium.HasValue && student.NgayHetHanPremium > now;
                bool switching = active && student.MaGoiPremium != package.MaGoiPremium;
                if (switching && !request.ReplaceExisting)
                    throw new PremiumWalletException("Cần xác nhận thay thế gói còn hạn. Không hoàn tiền hay chuyển ngày còn lại.");
                var start = active && !switching ? student.NgayHetHanPremium!.Value : now;
                student.MaGoiPremium = package.MaGoiPremium;
                student.NgayHetHanPremium = start.AddDays(package.SoNgay);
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

    public async Task<bool> CancelPremiumAsync(int studentId, CancelPremiumRequest request, CancellationToken ct)
    {
        bool demo = !db.Database.IsRelational();
        if (demo) await DemoLock.WaitAsync(ct);
        try
        {
            await using var tx = demo ? null : await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var student = await db.HoSoHocSinhs.FindAsync([studentId], ct);
            if (student == null) return false;
            if (student.MaGoiPremium == null && student.NgayHetHanPremium == null) return true;
            if (student.MaGoiPremium != request.PackageId || student.NgayHetHanPremium?.Ticks != request.ExpiryTicks)
                throw new PremiumWalletException("Gói đã thay đổi. Hãy tải lại trang trước khi hủy.");
            student.MaGoiPremium = null;
            student.NgayHetHanPremium = null;
            if (demo) student.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);
            try { await notifications.TaoThongBaoAsync(student.MaNguoiDung, "Đã hủy Premium", "Tài khoản trở về gói Tiêu chuẩn. Không hoàn tiền và vẫn giữ lịch sử thanh toán."); }
            catch (Exception ex) { logger.LogWarning(ex, "Premium cancellation saved; notification failed."); }
            return true;
        }
        finally { if (demo) DemoLock.Release(); }
    }

    private async Task<decimal> GetBalanceAsync(int userId, CancellationToken ct) =>
        await db.ViTiens.Where(x => x.MaNguoiDung == userId).Select(x => (decimal?)x.SoDuKhaDung).SingleOrDefaultAsync(ct) ?? 0m;
}
