using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// Adapter cài đặt tạm thời 4 hàm lõi IWalletService để TV4 (Đặt lịch -> Escrow -> Hoàn tiền / Quyết toán 80/20)
/// vận hành khép kín 100% trước khi TV5 nâng cấp module ví lên nhánh evolve_01.
/// Được đăng ký qua TryAddScoped nên khi TV5 đăng ký WalletService thật, hệ thống tự động ưu tiên TV5.
/// </summary>
public sealed class FallbackWalletServiceAdapter(ApplicationDbContext db) : IWalletService
{
    private async Task<IDbContextTransaction?> BeginIfNeededAsync(CancellationToken ct)
    {
        if (db.Database.IsRelational() && db.Database.CurrentTransaction == null)
            return await db.Database.BeginTransactionAsync(ct);
        return null;
    }

    private static byte[] NextRowVersion() => Guid.NewGuid().ToByteArray().Take(8).ToArray();

    public async Task<ViTien?> GetOrCreateWalletByUserIdAsync(int maNguoiDung, CancellationToken ct = default)
    {
        var wallet = await db.ViTiens.FirstOrDefaultAsync(x => x.MaNguoiDung == maNguoiDung, ct);
        if (wallet != null) return wallet;

        if (!await db.NguoiDungs.AnyAsync(x => x.MaNguoiDung == maNguoiDung, ct))
            return null;

        wallet = new ViTien
        {
            MaNguoiDung = maNguoiDung,
            SoDuKhaDung = 0,
            SoDuDongBang = 0,
            NgayCapNhat = DateTime.UtcNow,
            RowVersion = db.Database.IsRelational() ? null : NextRowVersion()
        };
        db.ViTiens.Add(wallet);
        await db.SaveChangesAsync(ct);
        return wallet;
    }

    public async Task<WalletOperationResult> TruTienMuaKhoaHocAsync(int maHocSinh, int maKhoaHoc, decimal soTien, CancellationToken ct = default)
    {
        if (soTien < 0) return WalletOperationResult.Fail("Số tiền thanh toán không hợp lệ.");

        var student = await db.HoSoHocSinhs.FirstOrDefaultAsync(x => x.MaHoSoHocSinh == maHocSinh, ct);
        if (student == null) return WalletOperationResult.Fail("Không tìm thấy hồ sơ học sinh.");

        var wallet = await GetOrCreateWalletByUserIdAsync(student.MaNguoiDung, ct);
        if (wallet == null) return WalletOperationResult.Fail("Không tìm thấy ví người dùng.");
        if (wallet.SoDuKhaDung < soTien)
            return WalletOperationResult.Fail($"Số dư khả dụng ({wallet.SoDuKhaDung:N0}đ) không đủ để thanh toán {soTien:N0}đ.");

        await using var tx = await BeginIfNeededAsync(ct);
        try
        {
            var before = wallet.SoDuKhaDung;
            wallet.SoDuKhaDung -= soTien;
            wallet.NgayCapNhat = DateTime.UtcNow;
            if (!db.Database.IsRelational()) wallet.RowVersion = NextRowVersion();

            var gd = new GiaoDichVi
            {
                MaViTien = wallet.MaViTien,
                SoTien = -soTien,
                SoDuTruoc = before,
                SoDuSau = wallet.SoDuKhaDung,
                LoaiGiaoDich = LoaiGiaoDichVi.ThanhToanKhoaHoc,
                MoTa = $"Thanh toán mua khóa học #{maKhoaHoc}",
                NgayTao = DateTime.UtcNow,
                TrangThai = TrangThaiGiaoDich.ThanhCong
            };
            db.GiaoDichVis.Add(gd);
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return WalletOperationResult.Ok("Thanh toán khóa học thành công.", wallet.SoDuKhaDung, wallet.SoDuDongBang, gd.MaGiaoDichVi, maKhoaHoc);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            return WalletOperationResult.Fail("Số dư ví vừa thay đổi đồng thời. Vui lòng thử lại.");
        }
    }

    public async Task<WalletOperationResult> TamGiuTienDatLichAsync(int maHocSinh, int maDatLich, decimal soTien, CancellationToken ct = default)
    {
        if (soTien <= 0) return WalletOperationResult.Fail("Số tiền tạm giữ phải lớn hơn 0.");

        var student = await db.HoSoHocSinhs.FirstOrDefaultAsync(x => x.MaHoSoHocSinh == maHocSinh, ct);
        if (student == null) return WalletOperationResult.Fail("Không tìm thấy hồ sơ học sinh.");

        if (await db.KhoanTamGius.AnyAsync(x => x.MaDatLich == maDatLich, ct))
            return WalletOperationResult.Fail("Lịch đặt này đã được ký quỹ tạm giữ trước đó.");

        var wallet = await GetOrCreateWalletByUserIdAsync(student.MaNguoiDung, ct);
        if (wallet == null) return WalletOperationResult.Fail("Không tìm thấy ví học sinh.");
        if (wallet.SoDuKhaDung < soTien)
            return WalletOperationResult.Fail($"Số dư khả dụng ({wallet.SoDuKhaDung:N0}đ) không đủ để đặt lịch ({soTien:N0}đ). Vui lòng nạp thêm tiền vào ví.");

        await using var tx = await BeginIfNeededAsync(ct);
        try
        {
            var before = wallet.SoDuKhaDung;
            wallet.SoDuKhaDung -= soTien;
            wallet.SoDuDongBang += soTien;
            wallet.NgayCapNhat = DateTime.UtcNow;
            if (!db.Database.IsRelational()) wallet.RowVersion = NextRowVersion();

            var gd = new GiaoDichVi
            {
                MaViTien = wallet.MaViTien,
                SoTien = -soTien,
                SoDuTruoc = before,
                SoDuSau = wallet.SoDuKhaDung,
                LoaiGiaoDich = LoaiGiaoDichVi.TamGiuDatLich,
                MoTa = $"Tạm giữ tiền đặt lịch gia sư 1-1 #{maDatLich}",
                NgayTao = DateTime.UtcNow,
                TrangThai = TrangThaiGiaoDich.ThanhCong
            };
            db.GiaoDichVis.Add(gd);

            var escrow = new KhoanTamGiu
            {
                MaDatLich = maDatLich,
                SoTien = soTien,
                NgayGiu = DateTime.UtcNow,
                DaGiaiPhong = false
            };
            db.KhoanTamGius.Add(escrow);

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return WalletOperationResult.Ok("Đã tạm giữ học phí thành công.", wallet.SoDuKhaDung, wallet.SoDuDongBang, gd.MaGiaoDichVi, escrow.MaKhoanTamGiu);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            return WalletOperationResult.Fail("Xung đột cập nhật ví đồng thời. Vui lòng thử lại.");
        }
    }

    public async Task<WalletOperationResult> HoanTienHuyLichAsync(int maYeuCauHuy, int maDatLich, decimal soTienHoan, CancellationToken ct = default)
    {
        var booking = await db.DatLichs
            .Include(x => x.HoSoHocSinh)
            .Include(x => x.KhoanTamGiu)
            .FirstOrDefaultAsync(x => x.MaDatLich == maDatLich, ct);

        if (booking?.HoSoHocSinh == null)
            return WalletOperationResult.Fail("Không tìm thấy thông tin đặt lịch cần hoàn tiền.");

        var escrow = booking.KhoanTamGiu;
        if (escrow == null)
            return WalletOperationResult.Fail("Không tìm thấy khoản tạm giữ (Escrow) cho buổi học này.");
        if (escrow.DaGiaiPhong)
            return WalletOperationResult.Fail("Khoản tạm giữ của buổi học này đã được giải phóng trước đó.");

        var wallet = await GetOrCreateWalletByUserIdAsync(booking.HoSoHocSinh.MaNguoiDung, ct);
        if (wallet == null) return WalletOperationResult.Fail("Không tìm thấy ví học sinh.");

        var actualRefund = Math.Clamp(soTienHoan, 0m, escrow.SoTien);

        await using var tx = await BeginIfNeededAsync(ct);
        try
        {
            var before = wallet.SoDuKhaDung;
            wallet.SoDuDongBang = Math.Max(0m, wallet.SoDuDongBang - escrow.SoTien);
            wallet.SoDuKhaDung += actualRefund;
            wallet.NgayCapNhat = DateTime.UtcNow;
            if (!db.Database.IsRelational()) wallet.RowVersion = NextRowVersion();

            var gd = new GiaoDichVi
            {
                MaViTien = wallet.MaViTien,
                SoTien = actualRefund,
                SoDuTruoc = before,
                SoDuSau = wallet.SoDuKhaDung,
                LoaiGiaoDich = LoaiGiaoDichVi.HoanTienHuyLich,
                MoTa = $"Hoàn tiền hủy buổi học 1-1 #{maDatLich}",
                NgayTao = DateTime.UtcNow,
                TrangThai = TrangThaiGiaoDich.ThanhCong
            };
            db.GiaoDichVis.Add(gd);
            await db.SaveChangesAsync(ct);

            var hoanTien = new HoanTien
            {
                MaYeuCauHuy = maYeuCauHuy,
                MaGiaoDichVi = gd.MaGiaoDichVi,
                SoTienHoan = actualRefund,
                NgayHoanTien = DateTime.UtcNow,
                TrangThai = true
            };
            db.HoanTiens.Add(hoanTien);

            escrow.DaGiaiPhong = true;
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return WalletOperationResult.Ok($"Đã hoàn {actualRefund:N0}đ về ví học sinh.", wallet.SoDuKhaDung, wallet.SoDuDongBang, gd.MaGiaoDichVi, hoanTien.MaHoanTien);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            return WalletOperationResult.Fail("Xung đột cập nhật ví khi hoàn tiền. Vui lòng thử lại.");
        }
    }

    public async Task<WalletOperationResult> QuyetToanBuoiHocAsync(int maDatLich, CancellationToken ct = default)
    {
        var booking = await db.DatLichs
            .Include(x => x.HoSoHocSinh)
            .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien)
            .Include(x => x.KhoanTamGiu)
            .FirstOrDefaultAsync(x => x.MaDatLich == maDatLich, ct);

        if (booking?.HoSoHocSinh == null || booking.LichRanhGiaoVien?.HoSoGiaoVien == null)
            return WalletOperationResult.Fail("Không tìm thấy đầy đủ hồ sơ học sinh/giáo viên để quyết toán.");

        var escrow = booking.KhoanTamGiu;
        if (escrow == null)
            return WalletOperationResult.Fail("Không tìm thấy khoản tạm giữ để quyết toán.");
        if (escrow.DaGiaiPhong)
            return WalletOperationResult.Fail("Khoản tạm giữ đã được quyết toán trước đó.");

        var studentWallet = await GetOrCreateWalletByUserIdAsync(booking.HoSoHocSinh.MaNguoiDung, ct);
        var teacherWallet = await GetOrCreateWalletByUserIdAsync(booking.LichRanhGiaoVien.HoSoGiaoVien.MaNguoiDung, ct);
        if (studentWallet == null || teacherWallet == null)
            return WalletOperationResult.Fail("Không tìm thấy ví người dùng để thực hiện quyết toán.");

        var commissionPolicy = await db.ChinhSachHoaHongs
            .Where(x => x.HieuLuc)
            .OrderByDescending(x => x.NgayApDung)
            .FirstOrDefaultAsync(ct);

        var platformRate = commissionPolicy?.TiLeSanNhan ?? 0.20;
        var platformFee = Math.Round(escrow.SoTien * (decimal)platformRate, 0, MidpointRounding.AwayFromZero);
        var teacherIncome = escrow.SoTien - platformFee;

        await using var tx = await BeginIfNeededAsync(ct);
        try
        {
            studentWallet.SoDuDongBang = Math.Max(0m, studentWallet.SoDuDongBang - escrow.SoTien);
            studentWallet.NgayCapNhat = DateTime.UtcNow;
            if (!db.Database.IsRelational()) studentWallet.RowVersion = NextRowVersion();

            var teacherBefore = teacherWallet.SoDuKhaDung;
            teacherWallet.SoDuKhaDung += teacherIncome;
            teacherWallet.NgayCapNhat = DateTime.UtcNow;
            if (!db.Database.IsRelational()) teacherWallet.RowVersion = NextRowVersion();

            var gdTeacher = new GiaoDichVi
            {
                MaViTien = teacherWallet.MaViTien,
                SoTien = teacherIncome,
                SoDuTruoc = teacherBefore,
                SoDuSau = teacherWallet.SoDuKhaDung,
                LoaiGiaoDich = LoaiGiaoDichVi.QuyetToanDoanhThu,
                MoTa = $"Quyết toán buổi học 1-1 #{maDatLich} (chiết khấu sàn {platformRate * 100:0.#}%)",
                NgayTao = DateTime.UtcNow,
                TrangThai = TrangThaiGiaoDich.ThanhCong
            };
            db.GiaoDichVis.Add(gdTeacher);

            var split = new PhanChiaDoanhThu
            {
                MaKhoanTamGiu = escrow.MaKhoanTamGiu,
                MaChinhSachHoaHong = commissionPolicy?.MaChinhSachHoaHong,
                TongTien = escrow.SoTien,
                TienGiaoVienNhan = teacherIncome,
                TienSanNhan = platformFee,
                TiLeHoaHong = platformRate,
                NgayQuyetToan = DateTime.UtcNow
            };
            db.PhanChiaDoanhThus.Add(split);

            escrow.DaGiaiPhong = true;
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return WalletOperationResult.Ok($"Đã quyết toán {teacherIncome:N0}đ vào ví giáo viên.", teacherWallet.SoDuKhaDung, teacherWallet.SoDuDongBang, gdTeacher.MaGiaoDichVi, split.MaPhanChia);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            return WalletOperationResult.Fail("Xung đột cập nhật ví khi quyết toán. Vui lòng thử lại.");
        }
    }

    public Task<TopupInitResult> KhoiTaoNapTienVietQRAsync(int maNguoiDung, decimal soTien, string phuongThuc = "VietQR", CancellationToken ct = default) =>
        Task.FromResult(new TopupInitResult { Success = false, Message = "Chức năng nạp VietQR thuộc module Ví của TV5." });

    public Task<WalletOperationResult> XacThucWebhookNapTienAsync(string maGiaoDichCong, decimal soTien, string? idempotencyKey = null, CancellationToken ct = default) =>
        Task.FromResult(WalletOperationResult.Fail("Chức năng Webhook nạp tiền thuộc module Ví của TV5."));

    public Task<WalletOperationResult> ThemTaiKhoanNhanTienAsync(int maHoSoGiaoVien, string tenNganHang, string soTaiKhoan, string tenChuTaiKhoan, string? chiNhanh, bool macDinh, CancellationToken ct = default) =>
        Task.FromResult(WalletOperationResult.Fail("Chức năng tài khoản ngân hàng thuộc module Ví của TV5."));

    public Task<WalletOperationResult> DatTaiKhoanMacDinhAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, CancellationToken ct = default) =>
        Task.FromResult(WalletOperationResult.Fail("Chức năng tài khoản ngân hàng thuộc module Ví của TV5."));

    public Task<WalletOperationResult> XoaTaiKhoanNhanTienAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, CancellationToken ct = default) =>
        Task.FromResult(WalletOperationResult.Fail("Chức năng tài khoản ngân hàng thuộc module Ví của TV5."));

    public Task<WalletOperationResult> YeuCauRutTienAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, decimal soTien, string? ghiChu = null, CancellationToken ct = default) =>
        Task.FromResult(WalletOperationResult.Fail("Chức năng rút tiền thuộc module Ví của TV5."));

    public Task<WalletOperationResult> DuyetLenhRutTienAsync(int maLenhRut, bool chapNhan, string? lyDoHoacGhiChu = null, CancellationToken ct = default) =>
        Task.FromResult(WalletOperationResult.Fail("Chức năng duyệt lệnh rút thuộc module Ví của TV5."));
}
