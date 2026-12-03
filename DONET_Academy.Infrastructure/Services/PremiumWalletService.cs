using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Services;

// Chỉ xử lý giao dịch mua Premium; không thay thế nạp/rút/escrow của TV5.
// Dùng sổ cái hiện có, không tạo số dư giả. Caller quản lý transaction và SaveChanges.
public sealed class PremiumWalletService(ApplicationDbContext db) : IPremiumWalletService
{
    public async Task<bool> TruTienMuaPremiumAsync(int maHocSinh, int maGoiPremium, decimal soTien, Guid requestId, CancellationToken ct = default)
    {
        if (requestId == Guid.Empty || soTien <= 0 || soTien != decimal.Truncate(soTien))
            throw new PremiumWalletException("Thông tin thanh toán không hợp lệ.");
        if (db.Database.IsRelational() && db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Premium phải chạy trong transaction của caller.");

        var student = await db.HoSoHocSinhs.FindAsync([maHocSinh], ct);
        if (student == null) throw new PremiumWalletException("Không tìm thấy học sinh.");
        var wallet = await db.ViTiens.SingleOrDefaultAsync(x => x.MaNguoiDung == student.MaNguoiDung, ct);
        if (wallet == null) throw new PremiumWalletException("Bạn chưa có ví. Vui lòng nạp tiền trước.");
        var prefix = $"PREMIUM:{requestId:N}:";
        var reference = $"{prefix}{maGoiPremium}";
        var previous = await db.GiaoDichVis.SingleOrDefaultAsync(x => x.MaViTien == wallet.MaViTien &&
            x.LoaiGiaoDich == LoaiGiaoDichVi.ThanhToanPremium && x.MoTa != null && x.MoTa.StartsWith(prefix), ct);
        if (previous != null)
        {
            if (previous.MoTa != reference || previous.TrangThai != TrangThaiGiaoDich.ThanhCong)
                throw new PremiumWalletException("Mã yêu cầu đã được sử dụng cho giao dịch khác.");
            // Giá có thể thay đổi sau giao dịch; retry cùng gói không ghi nợ lần hai.
            return false;
        }
        if (wallet.SoDuKhaDung < soTien)
            throw new PremiumWalletException("Số dư ví không đủ để mua Premium.");

        var before = wallet.SoDuKhaDung;
        wallet.SoDuKhaDung -= soTien;
        wallet.NgayCapNhat = DateTime.UtcNow;
        if (!db.Database.IsRelational()) wallet.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();
        db.GiaoDichVis.Add(new GiaoDichVi
        {
            MaViTien = wallet.MaViTien,
            SoTien = -soTien,
            SoDuTruoc = before,
            SoDuSau = wallet.SoDuKhaDung,
            LoaiGiaoDich = LoaiGiaoDichVi.ThanhToanPremium,
            MoTa = reference,
            TrangThai = TrangThaiGiaoDich.ThanhCong
        });
        return true;
    }
}
