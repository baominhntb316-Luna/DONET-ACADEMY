using System.Collections.Concurrent;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Services
{
    internal static class WalletConcurrencyLocks
    {
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> WalletLocks = new();
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> UserInitLocks = new();

        public static SemaphoreSlim GetWalletLock(int maViTien) =>
            WalletLocks.GetOrAdd(maViTien, static _ => new SemaphoreSlim(1, 1));

        public static SemaphoreSlim GetUserInitLock(int maNguoiDung) =>
            UserInitLocks.GetOrAdd(maNguoiDung, static _ => new SemaphoreSlim(1, 1));
    }

    public class WalletService : IWalletService
    {
        private readonly ApplicationDbContext _db;

        public WalletService(ApplicationDbContext db)
        {
            _db = db;
        }

        private static SemaphoreSlim GetLock(int key) =>
            WalletConcurrencyLocks.GetWalletLock(key);

        private static string FormatRefundDescription(string? lyDoMoTa, string defaultMoTa, int maDatLich, int maYeuCauHuy)
        {
            if (string.IsNullOrWhiteSpace(lyDoMoTa))
                return defaultMoTa;

            var trimmed = lyDoMoTa.Trim();
            if (trimmed.Contains($"[DatLich:#{maDatLich}]", StringComparison.Ordinal))
            {
                return trimmed.Contains("[YeuCauHuy:#", StringComparison.Ordinal)
                    ? trimmed
                    : $"{trimmed} [YeuCauHuy:#{maYeuCauHuy}]";
            }

            return trimmed.Contains("[YeuCauHuy:#", StringComparison.Ordinal)
                ? $"{trimmed} [DatLich:#{maDatLich}]"
                : $"{trimmed} [DatLich:#{maDatLich}][YeuCauHuy:#{maYeuCauHuy}]";
        }

        private async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action, CancellationToken ct)
        {
            if (!_db.Database.IsRelational() || _db.Database.CurrentTransaction != null)
            {
                return await action();
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                var result = await action();
                await tx.CommitAsync(ct);
                return result;
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        private async Task<ViTien?> GetOrCreateWalletRowAsync(int maNguoiDung, CancellationToken ct = default)
        {
            var wallet = await _db.ViTiens
                .FirstOrDefaultAsync(v => v.MaNguoiDung == maNguoiDung, ct);

            if (wallet != null) return wallet;

            var initGate = WalletConcurrencyLocks.GetUserInitLock(maNguoiDung);
            await initGate.WaitAsync(ct);
            try
            {
                wallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == maNguoiDung, ct);
                if (wallet != null) return wallet;

                var userExists = await _db.NguoiDungs.AnyAsync(n => n.MaNguoiDung == maNguoiDung, ct);
                if (!userExists) return null;

                wallet = new ViTien
                {
                    MaNguoiDung = maNguoiDung,
                    SoDuKhaDung = 0,
                    SoDuDongBang = 0,
                    NgayCapNhat = DateTime.UtcNow
                };
                _db.ViTiens.Add(wallet);
                await _db.SaveChangesAsync(ct);
                return wallet;
            }
            finally
            {
                initGate.Release();
            }
        }

        public async Task<ViTien?> GetOrCreateWalletByUserIdAsync(int maNguoiDung, CancellationToken ct = default)
        {
            var existing = await GetOrCreateWalletRowAsync(maNguoiDung, ct);
            if (existing == null) return null;

            return await _db.ViTiens
                .Include(v => v.GiaoDichVis.OrderByDescending(g => g.NgayTao))
                .Include(v => v.GiaoDichThanhToans.OrderByDescending(g => g.NgayTao))
                .FirstOrDefaultAsync(v => v.MaViTien == existing.MaViTien, ct);
        }

        public async Task<TopupInitResult> KhoiTaoNapTienVietQRAsync(int maNguoiDung, decimal soTien, string phuongThuc = "VietQR", CancellationToken ct = default)
        {
            if (soTien < 10000 || soTien > 100000000 || soTien != decimal.Truncate(soTien))
            {
                return new TopupInitResult
                {
                    Success = false,
                    Message = "Số tiền nạp tối thiểu là 10.000 VNĐ."
                };
            }

            var wallet = await GetOrCreateWalletByUserIdAsync(maNguoiDung, ct);
            if (wallet == null)
            {
                return new TopupInitResult
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng để khởi tạo ví."
                };
            }

            var maGiaoDichCong = $"VQR{Guid.NewGuid():N}";
            var gdtt = new GiaoDichThanhToan
            {
                MaViTien = wallet.MaViTien,
                MaGiaoDichNgoai = maGiaoDichCong,
                PhuongThuc = phuongThuc,
                SoTien = soTien,
                NgayTao = DateTime.UtcNow,
                TrangThai = TrangThaiGiaoDich.DangXuLy
            };

            _db.GiaoDichThanhToans.Add(gdtt);
            await _db.SaveChangesAsync(ct);

            return new TopupInitResult
            {
                Success = true,
                Message = "Đã khởi tạo mã thanh toán VietQR.",
                MaGiaoDichThanhToan = gdtt.MaGiaoDichThanhToan,
                MaGiaoDichCong = maGiaoDichCong,
                SoTien = soTien,
                NoiDungChuyenKhoan = $"DONET NAP {maGiaoDichCong}"
            };
        }

        public async Task<WalletOperationResult> XacThucWebhookNapTienAsync(string maGiaoDichCong, decimal soTien, string? idempotencyKey = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(maGiaoDichCong) || soTien <= 0)
                return WalletOperationResult.Fail("Thông tin webhook không hợp lệ.");

            var effectiveKey = maGiaoDichCong; // Mã giao dịch cổng là khóa duy nhất của giao dịch.

            var gdtt = await _db.GiaoDichThanhToans
                .FirstOrDefaultAsync(g => g.MaGiaoDichNgoai == maGiaoDichCong, ct);

            if (gdtt == null)
                return WalletOperationResult.Fail($"Không tìm thấy giao dịch cổng '{maGiaoDichCong}'.");

            var gate = GetLock(gdtt.MaViTien);
            await gate.WaitAsync(ct);
            try
            {
                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(gdtt).ReloadAsync(ct);
                    if (gdtt.SoTien != soTien) return WalletOperationResult.Fail("Số tiền không khớp.");
                    // Idempotency check: chống cộng tiền 2 lần
                    // Giao dịch đã thất bại/hủy không được webhook "lật" lại thành công.
                    if (gdtt.TrangThai == TrangThaiGiaoDich.ThatBai)
                        return WalletOperationResult.Fail("Giao dịch đã thất bại hoặc đã bị hủy, không thể xác nhận lại.");
                    if (gdtt.TrangThai == TrangThaiGiaoDich.ThanhCong)
                    {
                        var existingWallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaViTien == gdtt.MaViTien, ct);
                        return WalletOperationResult.Ok(
                            "Giao dịch đã được xử lý trước đó (Idempotent).",
                            existingWallet?.SoDuKhaDung,
                            existingWallet?.SoDuDongBang,
                            referenceId: gdtt.MaGiaoDichThanhToan);
                    }

                    var keyTag = $"[Key:{effectiveKey}]";
                    var duplicatedLedger = await _db.GiaoDichVis.AnyAsync(
                        g => g.MaViTien == gdtt.MaViTien && g.MoTa != null && g.MoTa.Contains(keyTag), ct);

                    if (duplicatedLedger)
                    {
                        var existingWallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaViTien == gdtt.MaViTien, ct);
                        return WalletOperationResult.Ok(
                            "Bút toán đã được ghi nhận trước đó (Idempotent).",
                            existingWallet?.SoDuKhaDung,
                            existingWallet?.SoDuDongBang);
                    }

                    if (gdtt.SoTien != soTien)
                        return WalletOperationResult.Fail("Số tiền webhook không khớp với giao dịch đã tạo.");

                    var wallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaViTien == gdtt.MaViTien, ct);
                    if (wallet == null)
                        return WalletOperationResult.Fail("Không tìm thấy ví tiền.");

                    var soDuTruoc = wallet.SoDuKhaDung;
                    var soDuSau = soDuTruoc + soTien;

                    wallet.SoDuKhaDung = soDuSau;
                    wallet.NgayCapNhat = DateTime.UtcNow;
                    gdtt.TrangThai = TrangThaiGiaoDich.ThanhCong;

                    var ledger = new GiaoDichVi
                    {
                        MaViTien = wallet.MaViTien,
                        SoTien = soTien,
                        SoDuTruoc = soDuTruoc,
                        SoDuSau = soDuSau,
                        LoaiGiaoDich = LoaiGiaoDichVi.NapTien,
                        MoTa = $"Nạp tiền qua {gdtt.PhuongThuc} ({maGiaoDichCong}) {keyTag}",
                        NgayTao = DateTime.UtcNow,
                        TrangThai = TrangThaiGiaoDich.ThanhCong
                    };

                    _db.GiaoDichVis.Add(ledger);
                    await _db.SaveChangesAsync(ct);

                    return WalletOperationResult.Ok(
                        $"Nạp thành công {soTien:N0} VNĐ vào ví.",
                        wallet.SoDuKhaDung,
                        wallet.SoDuDongBang,
                        ledger.MaGiaoDichVi,
                        gdtt.MaGiaoDichThanhToan);
                }, ct);
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<WalletOperationResult> TruTienMuaKhoaHocAsync(int maHocSinh, int maKhoaHoc, decimal soTien, CancellationToken ct = default)
        {
            if (soTien <= 0)
                return WalletOperationResult.Fail("Số tiền thanh toán phải lớn hơn 0.");

            var hs = await _db.HoSoHocSinhs.FirstOrDefaultAsync(h => h.MaHoSoHocSinh == maHocSinh, ct);
            if (hs == null)
                return WalletOperationResult.Fail("Không tìm thấy hồ sơ học sinh.");

            var wallet = await GetOrCreateWalletRowAsync(hs.MaNguoiDung, ct);
            if (wallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền của học sinh.");

            var gate = GetLock(wallet.MaViTien);
            await gate.WaitAsync(ct);
            try
            {
                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(wallet).ReloadAsync(ct);
                    if (wallet.SoDuKhaDung < soTien)
                        return WalletOperationResult.Fail($"Số dư khả dụng không đủ (hiện có {wallet.SoDuKhaDung:N0} VNĐ, cần {soTien:N0} VNĐ).");

                    var soDuTruoc = wallet.SoDuKhaDung;
                    var soDuSau = soDuTruoc - soTien;

                    wallet.SoDuKhaDung = soDuSau;
                    wallet.NgayCapNhat = DateTime.UtcNow;

                    var ledger = new GiaoDichVi
                    {
                        MaViTien = wallet.MaViTien,
                        SoTien = soTien,
                        SoDuTruoc = soDuTruoc,
                        SoDuSau = soDuSau,
                        LoaiGiaoDich = LoaiGiaoDichVi.ThanhToanKhoaHoc,
                        MoTa = $"Thanh toán khóa học tri thức [KhoaHoc:#{maKhoaHoc}]",
                        NgayTao = DateTime.UtcNow,
                        TrangThai = TrangThaiGiaoDich.ThanhCong
                    };

                    _db.GiaoDichVis.Add(ledger);
                    await _db.SaveChangesAsync(ct);

                    return WalletOperationResult.Ok(
                        $"Đã trừ {soTien:N0} VNĐ cho khóa học #{maKhoaHoc}.",
                        wallet.SoDuKhaDung,
                        wallet.SoDuDongBang,
                        ledger.MaGiaoDichVi,
                        maKhoaHoc);
                }, ct);
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<WalletOperationResult> TamGiuTienDatLichAsync(int maHocSinh, int maDatLich, decimal soTien, CancellationToken ct = default)
        {
            if (soTien <= 0)
                return WalletOperationResult.Fail("Số tiền tạm giữ phải lớn hơn 0.");

            var hs = await _db.HoSoHocSinhs.FirstOrDefaultAsync(h => h.MaHoSoHocSinh == maHocSinh, ct);
            if (hs == null)
                return WalletOperationResult.Fail("Không tìm thấy hồ sơ học sinh.");

            var wallet = await GetOrCreateWalletRowAsync(hs.MaNguoiDung, ct);
            if (wallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền của học sinh.");

            var gate = GetLock(wallet.MaViTien);
            await gate.WaitAsync(ct);
            try
            {
                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(wallet).ReloadAsync(ct);
                    var existedEscrow = await _db.KhoanTamGius.AnyAsync(k => k.MaDatLich == maDatLich, ct);
                    if (existedEscrow)
                        return WalletOperationResult.Fail($"Đặt lịch #{maDatLich} đã có khoản tạm giữ.");

                    if (wallet.SoDuKhaDung < soTien)
                        return WalletOperationResult.Fail($"Số dư khả dụng không đủ để đặt lịch (hiện có {wallet.SoDuKhaDung:N0} VNĐ).");

                    var soDuTruoc = wallet.SoDuKhaDung;
                    var soDuSau = soDuTruoc - soTien;

                    wallet.SoDuKhaDung = soDuSau;
                    wallet.SoDuDongBang += soTien;
                    wallet.NgayCapNhat = DateTime.UtcNow;

                    var escrow = new KhoanTamGiu
                    {
                        MaDatLich = maDatLich,
                        SoTien = soTien,
                        NgayGiu = DateTime.UtcNow,
                        DaGiaiPhong = false
                    };
                    _db.KhoanTamGius.Add(escrow);

                    var ledger = new GiaoDichVi
                    {
                        MaViTien = wallet.MaViTien,
                        SoTien = soTien,
                        SoDuTruoc = soDuTruoc,
                        SoDuSau = soDuSau,
                        LoaiGiaoDich = LoaiGiaoDichVi.TamGiuDatLich,
                        MoTa = $"Tạm giữ tiền đặt lịch 1-1 [DatLich:#{maDatLich}]",
                        NgayTao = DateTime.UtcNow,
                        TrangThai = TrangThaiGiaoDich.ThanhCong
                    };
                    _db.GiaoDichVis.Add(ledger);

                    await _db.SaveChangesAsync(ct);

                    return WalletOperationResult.Ok(
                        $"Đã tạm giữ {soTien:N0} VNĐ cho đặt lịch #{maDatLich}.",
                        wallet.SoDuKhaDung,
                        wallet.SoDuDongBang,
                        ledger.MaGiaoDichVi,
                        escrow.MaKhoanTamGiu);
                }, ct);
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<WalletOperationResult> HoanTienHuyLichAsync(int maYeuCauHuy, int maDatLich, decimal soTienHoan, CancellationToken ct = default, string? lyDoMoTa = null)
        {
            if (soTienHoan < 0)
                return WalletOperationResult.Fail("Số tiền hoàn không hợp lệ hoặc vượt quá khoản tạm giữ.");

            var escrow = await _db.KhoanTamGius
                .FirstOrDefaultAsync(k => k.MaDatLich == maDatLich, ct);

            if (escrow == null)
                return WalletOperationResult.Fail($"Không tìm thấy khoản tạm giữ cho đặt lịch #{maDatLich}.");

            if (escrow.DaGiaiPhong)
                return WalletOperationResult.Fail($"Khoản tạm giữ của đặt lịch #{maDatLich} đã được giải phóng trước đó.");

            if (soTienHoan > escrow.SoTien)
                return WalletOperationResult.Fail("Số tiền hoàn không hợp lệ hoặc vượt quá khoản tạm giữ.");

            // Nếu hoàn 0đ: chuyển sang quyết toán cho giáo viên & sàn để tiền không bị mất khỏi hệ thống
            if (soTienHoan == 0)
                return await QuyetToanBuoiHocAsync(maDatLich, ct);

            var datLich = await _db.DatLichs.FirstOrDefaultAsync(d => d.MaDatLich == maDatLich, ct);
            var hs = datLich != null ? await _db.HoSoHocSinhs.FirstOrDefaultAsync(h => h.MaHoSoHocSinh == datLich.MaHoSoHocSinh, ct) : null;
            var maNguoiDungHS = hs?.MaNguoiDung ?? 0;
            var studentWallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == maNguoiDungHS, ct);
            if (studentWallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền của học sinh.");

            // Hoàn toàn bộ (100%): chỉ cần khóa ví học sinh
            if (soTienHoan == escrow.SoTien)
            {
                var gate = GetLock(studentWallet.MaViTien);
                await gate.WaitAsync(ct);
                try
                {
                    return await ExecuteInTransactionAsync(async () =>
                    {
                        await _db.Entry(escrow).ReloadAsync(ct);
                        await _db.Entry(studentWallet).ReloadAsync(ct);
                        if (escrow.DaGiaiPhong)
                            return WalletOperationResult.Fail($"Khoản tạm giữ của đặt lịch #{maDatLich} đã được giải phóng trước đó.");

                        if (soTienHoan != escrow.SoTien)
                            return WalletOperationResult.Fail("Số tiền hoàn không hợp lệ hoặc vượt quá khoản tạm giữ.");

                        if (studentWallet.SoDuDongBang < escrow.SoTien)
                            return WalletOperationResult.Fail("Số dư tạm giữ không khớp.");

                        escrow.DaGiaiPhong = true;
                        studentWallet.SoDuDongBang -= escrow.SoTien;

                        var soDuTruoc = studentWallet.SoDuKhaDung;
                        var soDuSau = soDuTruoc + soTienHoan;
                        studentWallet.SoDuKhaDung = soDuSau;

                        var moTaHoan = FormatRefundDescription(
                            lyDoMoTa,
                            $"Hoàn tiền hủy lịch đúng hạn [DatLich:#{maDatLich}][YeuCauHuy:#{maYeuCauHuy}]",
                            maDatLich,
                            maYeuCauHuy);

                        var ledger = new GiaoDichVi
                        {
                            MaViTien = studentWallet.MaViTien,
                            SoTien = soTienHoan,
                            SoDuTruoc = soDuTruoc,
                            SoDuSau = soDuSau,
                            LoaiGiaoDich = LoaiGiaoDichVi.HoanTienHuyLich,
                            MoTa = moTaHoan,
                            NgayTao = DateTime.UtcNow,
                            TrangThai = TrangThaiGiaoDich.ThanhCong
                        };
                        _db.GiaoDichVis.Add(ledger);
                        await _db.SaveChangesAsync(ct);

                        var hoanTien = new HoanTien
                        {
                            MaYeuCauHuy = maYeuCauHuy,
                            MaGiaoDichVi = ledger.MaGiaoDichVi,
                            SoTienHoan = soTienHoan,
                            NgayHoanTien = DateTime.UtcNow,
                            TrangThai = true
                        };
                        _db.HoanTiens.Add(hoanTien);

                        studentWallet.NgayCapNhat = DateTime.UtcNow;
                        await _db.SaveChangesAsync(ct);

                        return WalletOperationResult.Ok(
                            $"Đã hoàn {soTienHoan:N0} VNĐ về ví học sinh.",
                            studentWallet.SoDuKhaDung,
                            studentWallet.SoDuDongBang,
                            ledger.MaGiaoDichVi,
                            maDatLich);
                    }, ct);
                }
                finally
                {
                    gate.Release();
                }
            }

            // Hoàn một phần + tất toán phần còn lại cho giáo viên & sàn
            var slot = datLich != null ? await _db.LichRanhGiaoViens.FirstOrDefaultAsync(l => l.MaLichRanh == datLich.MaLichRanh, ct) : null;
            var gv = slot != null ? await _db.HoSoGiaoViens.FirstOrDefaultAsync(g => g.MaHoSoGiaoVien == slot.MaHoSoGiaoVien, ct) : null;
            var teacherWallet = await GetOrCreateWalletRowAsync(gv?.MaNguoiDung ?? 0, ct);
            if (teacherWallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền của giáo viên.");

            var firstId = Math.Min(studentWallet.MaViTien, teacherWallet.MaViTien);
            var secondId = Math.Max(studentWallet.MaViTien, teacherWallet.MaViTien);
            var firstGate = GetLock(firstId);
            var secondGate = firstId == secondId ? null : GetLock(secondId);

            await firstGate.WaitAsync(ct);
            bool secondAcquired = false;
            try
            {
                if (secondGate != null)
                {
                    await secondGate.WaitAsync(ct);
                    secondAcquired = true;
                }

                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(escrow).ReloadAsync(ct);
                    await _db.Entry(studentWallet).ReloadAsync(ct);
                    await _db.Entry(teacherWallet).ReloadAsync(ct);

                    if (escrow.DaGiaiPhong || await _db.PhanChiaDoanhThus.AnyAsync(p => p.MaKhoanTamGiu == escrow.MaKhoanTamGiu, ct))
                        return WalletOperationResult.Fail($"Khoản tạm giữ của đặt lịch #{maDatLich} đã được giải phóng trước đó.");

                    if (soTienHoan <= 0 || soTienHoan >= escrow.SoTien)
                        return WalletOperationResult.Fail("Số tiền hoàn không hợp lệ hoặc vượt quá khoản tạm giữ.");

                    if (studentWallet.SoDuDongBang < escrow.SoTien)
                        return WalletOperationResult.Fail("Số dư tạm giữ không khớp.");

                    escrow.DaGiaiPhong = true;
                    studentWallet.SoDuDongBang -= escrow.SoTien;

                    // 1. Hoàn tiền một phần về ví học sinh
                    var studentBefore = studentWallet.SoDuKhaDung;
                    var studentAfter = studentBefore + soTienHoan;
                    studentWallet.SoDuKhaDung = studentAfter;
                    studentWallet.NgayCapNhat = DateTime.UtcNow;

                    var moTaHoan = FormatRefundDescription(
                        lyDoMoTa,
                        $"Hoàn một phần ({soTienHoan:N0}đ) theo chính sách hủy lịch [DatLich:#{maDatLich}][YeuCauHuy:#{maYeuCauHuy}]",
                        maDatLich,
                        maYeuCauHuy);

                    var ledger = new GiaoDichVi
                    {
                        MaViTien = studentWallet.MaViTien,
                        SoTien = soTienHoan,
                        SoDuTruoc = studentBefore,
                        SoDuSau = studentAfter,
                        LoaiGiaoDich = LoaiGiaoDichVi.HoanTienHuyLich,
                        MoTa = moTaHoan,
                        NgayTao = DateTime.UtcNow,
                        TrangThai = TrangThaiGiaoDich.ThanhCong
                    };
                    _db.GiaoDichVis.Add(ledger);
                    await _db.SaveChangesAsync(ct);

                    var hoanTien = new HoanTien
                    {
                        MaYeuCauHuy = maYeuCauHuy,
                        MaGiaoDichVi = ledger.MaGiaoDichVi,
                        SoTienHoan = soTienHoan,
                        NgayHoanTien = DateTime.UtcNow,
                        TrangThai = true
                    };
                    _db.HoanTiens.Add(hoanTien);

                    // 2. Tất toán phần còn lại cho giáo viên & sàn theo chính sách hoa hồng
                    decimal remaining = escrow.SoTien - soTienHoan;
                    var now = DateTime.UtcNow;
                    var policy = await _db.ChinhSachHoaHongs
                        .Where(c => c.HieuLuc && c.NgayApDung <= now && (c.HieuLucDen == null || c.HieuLucDen > now))
                        .OrderByDescending(c => c.NgayApDung)
                        .ThenByDescending(c => c.MaChinhSachHoaHong)
                        .FirstOrDefaultAsync(ct);

                    double tiLeSan = policy?.TiLeSanNhan ?? 0.20;
                    decimal tienSan = Math.Round(remaining * (decimal)tiLeSan, 0, MidpointRounding.AwayFromZero);
                    decimal tienGiaoVien = remaining - tienSan;

                    var split = new PhanChiaDoanhThu
                    {
                        MaKhoanTamGiu = escrow.MaKhoanTamGiu,
                        MaChinhSachHoaHong = policy?.MaChinhSachHoaHong,
                        TongTien = remaining,
                        TienGiaoVienNhan = tienGiaoVien,
                        TienSanNhan = tienSan,
                        TiLeHoaHong = tiLeSan,
                        NgayQuyetToan = now
                    };
                    _db.PhanChiaDoanhThus.Add(split);

                    if (tienGiaoVien > 0)
                    {
                        var teacherBefore = teacherWallet.SoDuKhaDung;
                        var teacherAfter = teacherBefore + tienGiaoVien;
                        teacherWallet.SoDuKhaDung = teacherAfter;
                        teacherWallet.NgayCapNhat = now;

                        var teacherLedger = new GiaoDichVi
                        {
                            MaViTien = teacherWallet.MaViTien,
                            SoTien = tienGiaoVien,
                            SoDuTruoc = teacherBefore,
                            SoDuSau = teacherAfter,
                            LoaiGiaoDich = LoaiGiaoDichVi.QuyetToanDoanhThu,
                            MoTa = $"Quyết toán phần còn lại ({remaining:N0}đ) sau hoàn {soTienHoan:N0}đ [DatLich:#{maDatLich}] ({(1 - tiLeSan) * 100:0.##}% GV / {tiLeSan * 100:0.##}% Sàn)",
                            NgayTao = now,
                            TrangThai = TrangThaiGiaoDich.ThanhCong
                        };
                        _db.GiaoDichVis.Add(teacherLedger);
                    }

                    await _db.SaveChangesAsync(ct);

                    return WalletOperationResult.Ok(
                        $"Đã hoàn {soTienHoan:N0} VNĐ về ví học sinh và tất toán phần còn lại {remaining:N0} VNĐ.",
                        studentWallet.SoDuKhaDung,
                        studentWallet.SoDuDongBang,
                        ledger.MaGiaoDichVi,
                        maDatLich);
                }, ct);
            }
            finally
            {
                if (secondAcquired) secondGate!.Release();
                firstGate.Release();
            }
        }

        public async Task<WalletOperationResult> QuyetToanBuoiHocAsync(int maDatLich, CancellationToken ct = default)
        {
            var escrow = await _db.KhoanTamGius
                .Include(k => k.PhanChiaDoanhThu)
                .FirstOrDefaultAsync(k => k.MaDatLich == maDatLich, ct);

            if (escrow == null)
                return WalletOperationResult.Fail($"Không tìm thấy khoản tạm giữ cho đặt lịch #{maDatLich}.");

            if (escrow.DaGiaiPhong || escrow.PhanChiaDoanhThu != null)
                return WalletOperationResult.Fail($"Buổi học #{maDatLich} đã được quyết toán trước đó.");

            var datLich = await _db.DatLichs.FirstOrDefaultAsync(d => d.MaDatLich == maDatLich, ct);
            var hs = datLich != null ? await _db.HoSoHocSinhs.FirstOrDefaultAsync(h => h.MaHoSoHocSinh == datLich.MaHoSoHocSinh, ct) : null;
            var slot = datLich != null ? await _db.LichRanhGiaoViens.FirstOrDefaultAsync(l => l.MaLichRanh == datLich.MaLichRanh, ct) : null;
            var gv = slot != null ? await _db.HoSoGiaoViens.FirstOrDefaultAsync(g => g.MaHoSoGiaoVien == slot.MaHoSoGiaoVien, ct) : null;

            var hsUserId = hs?.MaNguoiDung ?? 0;
            var gvUserId = gv?.MaNguoiDung ?? 0;

            var studentWallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == hsUserId, ct);
            var teacherWallet = await GetOrCreateWalletRowAsync(gvUserId, ct);

            if (studentWallet == null || teacherWallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền của học sinh hoặc giáo viên.");

            // Khóa cả 2 ví theo thứ tự MaViTien tăng dần để tránh deadlock và chống race condition số dư đóng băng
            var firstId = Math.Min(studentWallet.MaViTien, teacherWallet.MaViTien);
            var secondId = Math.Max(studentWallet.MaViTien, teacherWallet.MaViTien);
            var firstGate = GetLock(firstId);
            var secondGate = firstId == secondId ? null : GetLock(secondId);

            await firstGate.WaitAsync(ct);
            bool secondAcquired = false;
            try
            {
                if (secondGate != null)
                {
                    await secondGate.WaitAsync(ct);
                    secondAcquired = true;
                }

                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(escrow).ReloadAsync(ct);
                    await _db.Entry(studentWallet).ReloadAsync(ct);
                    await _db.Entry(teacherWallet).ReloadAsync(ct);
                    if (escrow.DaGiaiPhong || await _db.PhanChiaDoanhThus.AnyAsync(p => p.MaKhoanTamGiu == escrow.MaKhoanTamGiu, ct))
                        return WalletOperationResult.Fail($"Buổi học #{maDatLich} đã được quyết toán trước đó.");

                    // Lấy chính sách hoa hồng đang hiệu lực
                    var now = DateTime.UtcNow;
                    var policy = await _db.ChinhSachHoaHongs
                        .Where(c => c.HieuLuc && c.NgayApDung <= now && (c.HieuLucDen == null || c.HieuLucDen > now))
                        .OrderByDescending(c => c.NgayApDung)
                        .ThenByDescending(c => c.MaChinhSachHoaHong)
                        .FirstOrDefaultAsync(ct);

                    double tiLeSan = policy?.TiLeSanNhan ?? 0.20;
                    decimal tienSan = Math.Round(escrow.SoTien * (decimal)tiLeSan, 0, MidpointRounding.AwayFromZero);
                    decimal tienGiaoVien = escrow.SoTien - tienSan;

                    // Giải phóng tạm giữ từ ví học sinh
                    if (studentWallet.SoDuDongBang < escrow.SoTien) return WalletOperationResult.Fail("Số dư tạm giữ không khớp.");
                    escrow.DaGiaiPhong = true;
                    studentWallet.SoDuDongBang -= escrow.SoTien;
                    studentWallet.NgayCapNhat = now;

                    var split = new PhanChiaDoanhThu
                    {
                        MaKhoanTamGiu = escrow.MaKhoanTamGiu,
                        MaChinhSachHoaHong = policy?.MaChinhSachHoaHong,
                        TongTien = escrow.SoTien,
                        TienGiaoVienNhan = tienGiaoVien,
                        TienSanNhan = tienSan,
                        TiLeHoaHong = tiLeSan,
                        NgayQuyetToan = now
                    };
                    _db.PhanChiaDoanhThus.Add(split);

                    // Ghi có vào ví giáo viên (chỉ ghi bút toán khi phần chia cho giáo viên > 0)
                    int? ledgerId = null;
                    if (tienGiaoVien > 0)
                    {
                        var soDuTruoc = teacherWallet.SoDuKhaDung;
                        var soDuSau = soDuTruoc + tienGiaoVien;
                        teacherWallet.SoDuKhaDung = soDuSau;
                        teacherWallet.NgayCapNhat = now;

                        var ledger = new GiaoDichVi
                        {
                            MaViTien = teacherWallet.MaViTien,
                            SoTien = tienGiaoVien,
                            SoDuTruoc = soDuTruoc,
                            SoDuSau = soDuSau,
                            LoaiGiaoDich = LoaiGiaoDichVi.QuyetToanDoanhThu,
                            MoTa = $"Quyết toán buổi dạy 1-1 [DatLich:#{maDatLich}] ({(1 - tiLeSan) * 100:0.##}% GV / {tiLeSan * 100:0.##}% Sàn)",
                            NgayTao = now,
                            TrangThai = TrangThaiGiaoDich.ThanhCong
                        };
                        _db.GiaoDichVis.Add(ledger);
                        await _db.SaveChangesAsync(ct);
                        ledgerId = ledger.MaGiaoDichVi;
                    }
                    else
                    {
                        await _db.SaveChangesAsync(ct);
                    }

                    return WalletOperationResult.Ok(
                        $"Quyết toán thành công: GV nhận {tienGiaoVien:N0} VNĐ, Sàn nhận {tienSan:N0} VNĐ.",
                        teacherWallet.SoDuKhaDung,
                        teacherWallet.SoDuDongBang,
                        ledgerId,
                        split.MaPhanChia);
                }, ct);
            }
            finally
            {
                if (secondAcquired) secondGate!.Release();
                firstGate.Release();
            }
        }

        public async Task<WalletOperationResult> ThemTaiKhoanNhanTienAsync(
            int maHoSoGiaoVien,
            string tenNganHang,
            string soTaiKhoan,
            string tenChuTaiKhoan,
            string? chiNhanh,
            bool macDinh,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(tenNganHang) || string.IsNullOrWhiteSpace(soTaiKhoan) || string.IsNullOrWhiteSpace(tenChuTaiKhoan))
                return WalletOperationResult.Fail("Vui lòng nhập đầy đủ tên ngân hàng, số tài khoản và tên chủ tài khoản.");
            var tenNganHangSach = tenNganHang.Trim();
            if (tenNganHangSach.Length is < 2 or > 100)
                return WalletOperationResult.Fail(Tv5Validation.BankNameMessage);
            var soTaiKhoanSach = Tv5Validation.NormalizeBankAccount(soTaiKhoan);
            if (soTaiKhoanSach == null)
                return WalletOperationResult.Fail(Tv5Validation.BankAccountMessage);
            var chuTaiKhoanSach = Tv5Validation.NormalizeBankOwner(tenChuTaiKhoan);
            if (chuTaiKhoanSach == null)
                return WalletOperationResult.Fail(Tv5Validation.BankOwnerMessage);

            var teacher = await _db.HoSoGiaoViens.FirstOrDefaultAsync(g => g.MaHoSoGiaoVien == maHoSoGiaoVien, ct);
            if (teacher == null)
                return WalletOperationResult.Fail("Không tìm thấy hồ sơ giáo viên.");

            var existingAccounts = await _db.TaiKhoanNhanTiens
                .Where(t => t.MaHoSoGiaoVien == maHoSoGiaoVien)
                .ToListAsync(ct);

            if (existingAccounts.Any(t => t.SoTaiKhoan == soTaiKhoanSach &&
                                          string.Equals(t.TenNganHang.Trim(), tenNganHangSach, StringComparison.OrdinalIgnoreCase)))
                return WalletOperationResult.Fail("Tài khoản ngân hàng này đã được thêm.");

            if (macDinh || !existingAccounts.Any())
            {
                foreach (var acc in existingAccounts) acc.MacDinh = false;
                macDinh = true;
            }

            var entity = new TaiKhoanNhanTien
            {
                MaHoSoGiaoVien = maHoSoGiaoVien,
                HoSoGiaoVien = teacher,
                TenNganHang = tenNganHangSach,
                SoTaiKhoan = soTaiKhoanSach,
                TenChuTaiKhoan = chuTaiKhoanSach,
                ChiNhanh = string.IsNullOrWhiteSpace(chiNhanh) ? null : chiNhanh.Trim(),
                MacDinh = macDinh
            };

            _db.TaiKhoanNhanTiens.Add(entity);
            await _db.SaveChangesAsync(ct);

            return WalletOperationResult.Ok("Đã thêm tài khoản ngân hàng nhận tiền.", referenceId: entity.MaTaiKhoanNhanTien);
        }

        public async Task<WalletOperationResult> DatTaiKhoanMacDinhAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, CancellationToken ct = default)
        {
            var accounts = await _db.TaiKhoanNhanTiens
                .Where(t => t.MaHoSoGiaoVien == maHoSoGiaoVien)
                .ToListAsync(ct);

            var target = accounts.FirstOrDefault(t => t.MaTaiKhoanNhanTien == maTaiKhoanNhanTien);
            if (target == null)
                return WalletOperationResult.Fail("Không tìm thấy tài khoản ngân hàng.");

            foreach (var acc in accounts)
                acc.MacDinh = acc.MaTaiKhoanNhanTien == maTaiKhoanNhanTien;

            await _db.SaveChangesAsync(ct);
            return WalletOperationResult.Ok("Đã cập nhật tài khoản mặc định.", referenceId: maTaiKhoanNhanTien);
        }

        public async Task<WalletOperationResult> XoaTaiKhoanNhanTienAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, CancellationToken ct = default)
        {
            var account = await _db.TaiKhoanNhanTiens
                .FirstOrDefaultAsync(t => t.MaHoSoGiaoVien == maHoSoGiaoVien && t.MaTaiKhoanNhanTien == maTaiKhoanNhanTien, ct);

            if (account == null)
                return WalletOperationResult.Fail("Không tìm thấy tài khoản ngân hàng.");

            var hasAnyPayout = await _db.LenhRutTiens
                .AnyAsync(l => l.MaTaiKhoanNhanTien == maTaiKhoanNhanTien, ct);

            if (hasAnyPayout)
                return WalletOperationResult.Fail("Không thể xóa tài khoản ngân hàng đã có lịch sử hoặc lệnh rút tiền (để bảo toàn chứng từ đối soát).");

            _db.TaiKhoanNhanTiens.Remove(account);
            await _db.SaveChangesAsync(ct);
            return WalletOperationResult.Ok("Đã xóa tài khoản ngân hàng.");
        }

        public async Task<WalletOperationResult> YeuCauRutTienAsync(
            int maHoSoGiaoVien,
            int maTaiKhoanNhanTien,
            decimal soTien,
            string? ghiChu = null,
            CancellationToken ct = default)
        {
            if (soTien < 50000)
                return WalletOperationResult.Fail("Số tiền rút tối thiểu là 50.000 VNĐ.");

            var teacher = await _db.HoSoGiaoViens.FirstOrDefaultAsync(g => g.MaHoSoGiaoVien == maHoSoGiaoVien, ct);
            if (teacher == null)
                return WalletOperationResult.Fail("Không tìm thấy hồ sơ giáo viên.");

            var bankAccount = await _db.TaiKhoanNhanTiens
                .FirstOrDefaultAsync(t => t.MaTaiKhoanNhanTien == maTaiKhoanNhanTien && t.MaHoSoGiaoVien == maHoSoGiaoVien, ct);
            if (bankAccount == null)
                return WalletOperationResult.Fail("Tài khoản ngân hàng nhận tiền không hợp lệ.");

            var wallet = await GetOrCreateWalletByUserIdAsync(teacher.MaNguoiDung, ct);
            if (wallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền giáo viên.");

            var gate = GetLock(wallet.MaViTien);
            await gate.WaitAsync(ct);
            try
            {
                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(wallet).ReloadAsync(ct);
                    // Tính tổng tiền các lệnh đang chờ duyệt để tránh rút vượt quá số dư
                    var pendingTotal = await _db.LenhRutTiens
                        .Where(l => l.MaHoSoGiaoVien == maHoSoGiaoVien && l.TrangThai == TrangThaiLenhRut.ChoDuyet)
                        .SumAsync(l => l.SoTien, ct);

                    if (wallet.SoDuKhaDung - pendingTotal < soTien)
                        return WalletOperationResult.Fail($"Số dư khả dụng còn lại (sau khi trừ {pendingTotal:N0} VNĐ đang chờ duyệt) không đủ để rút {soTien:N0} VNĐ.");

                    var lenh = new LenhRutTien
                    {
                        MaHoSoGiaoVien = maHoSoGiaoVien,
                        HoSoGiaoVien = teacher,
                        MaTaiKhoanNhanTien = maTaiKhoanNhanTien,
                        TaiKhoanNhanTien = bankAccount,
                        SoTien = soTien,
                        NgayYeuCau = DateTime.UtcNow,
                        TrangThai = TrangThaiLenhRut.ChoDuyet,
                        GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? "Yêu cầu rút thu nhập giảng dạy" : ghiChu.Trim()
                    };

                    _db.LenhRutTiens.Add(lenh);
                    await _db.SaveChangesAsync(ct);

                    return WalletOperationResult.Ok(
                        $"Đã tạo lệnh rút tiền #RT-{lenh.MaLenhRut} ({soTien:N0} VNĐ), đang chờ Admin duyệt.",
                        wallet.SoDuKhaDung,
                        wallet.SoDuDongBang,
                        referenceId: lenh.MaLenhRut);
                }, ct);
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<WalletOperationResult> DuyetLenhRutTienAsync(int maLenhRut, bool chapNhan, string? lyDoHoacGhiChu = null, CancellationToken ct = default, int? adminXuLy = null)
        {
            var lenh = await _db.LenhRutTiens
                .Include(l => l.HoSoGiaoVien)
                .FirstOrDefaultAsync(l => l.MaLenhRut == maLenhRut, ct);

            if (lenh == null)
                return WalletOperationResult.Fail($"Không tìm thấy lệnh rút tiền #{maLenhRut}.");

            var gv = await _db.HoSoGiaoViens.FirstOrDefaultAsync(g => g.MaHoSoGiaoVien == lenh.MaHoSoGiaoVien, ct);
            var gvUserId = gv?.MaNguoiDung ?? 0;
            var wallet = await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == gvUserId, ct);
            if (wallet == null)
                return WalletOperationResult.Fail("Không tìm thấy ví tiền của giáo viên.");

            var gate = GetLock(wallet.MaViTien);
            await gate.WaitAsync(ct);
            try
            {
                return await ExecuteInTransactionAsync(async () =>
                {
                    await _db.Entry(lenh).ReloadAsync(ct);
                    await _db.Entry(wallet).ReloadAsync(ct);
                    if (lenh.TrangThai != TrangThaiLenhRut.ChoDuyet)
                        return WalletOperationResult.Fail("Lệnh rút tiền này đã được xử lý trước đó.");

                    if (!chapNhan)
                    {
                        lenh.TrangThai = TrangThaiLenhRut.TuChoi;
                        lenh.AdminXuLy = adminXuLy;
                        lenh.NgayXuLy = DateTime.UtcNow;
                        lenh.GhiChu = string.IsNullOrWhiteSpace(lyDoHoacGhiChu) ? "Admin từ chối lệnh rút tiền" : lyDoHoacGhiChu.Trim();
                        await _db.SaveChangesAsync(ct);
                        return WalletOperationResult.Ok($"Đã từ chối lệnh rút tiền #RT-{maLenhRut}.", referenceId: maLenhRut);
                    }

                    if (wallet.SoDuKhaDung < lenh.SoTien)
                        return WalletOperationResult.Fail($"Ví giáo viên không đủ số dư khả dụng ({wallet.SoDuKhaDung:N0} VNĐ) để duyệt lệnh {lenh.SoTien:N0} VNĐ.");

                    var soDuTruoc = wallet.SoDuKhaDung;
                    var soDuSau = soDuTruoc - lenh.SoTien;

                    wallet.SoDuKhaDung = soDuSau;
                    wallet.NgayCapNhat = DateTime.UtcNow;

                    lenh.TrangThai = TrangThaiLenhRut.DaChuyenTien;
                    lenh.AdminXuLy = adminXuLy;
                    lenh.NgayXuLy = DateTime.UtcNow;
                    if (!string.IsNullOrWhiteSpace(lyDoHoacGhiChu))
                        lenh.GhiChu = lyDoHoacGhiChu.Trim();

                    var ledger = new GiaoDichVi
                    {
                        MaViTien = wallet.MaViTien,
                        SoTien = lenh.SoTien,
                        SoDuTruoc = soDuTruoc,
                        SoDuSau = soDuSau,
                        LoaiGiaoDich = LoaiGiaoDichVi.RutTien,
                        MoTa = $"Rút tiền về tài khoản ngân hàng [LenhRut:#RT-{lenh.MaLenhRut}]",
                        NgayTao = DateTime.UtcNow,
                        TrangThai = TrangThaiGiaoDich.ThanhCong
                    };
                    _db.GiaoDichVis.Add(ledger);

                    await _db.SaveChangesAsync(ct);

                    return WalletOperationResult.Ok(
                        $"Đã duyệt và trừ {lenh.SoTien:N0} VNĐ từ ví giáo viên cho lệnh #RT-{maLenhRut}.",
                        wallet.SoDuKhaDung,
                        wallet.SoDuDongBang,
                        ledger.MaGiaoDichVi,
                        lenh.MaLenhRut);
                }, ct);
            }
            finally
            {
                gate.Release();
            }
        }
    }
}
