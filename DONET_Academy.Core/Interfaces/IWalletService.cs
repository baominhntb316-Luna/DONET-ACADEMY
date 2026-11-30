using DONET_Academy.Core.Entities;

namespace DONET_Academy.Core.Interfaces
{
    public sealed class WalletOperationResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public decimal? NewBalance { get; init; }
        public decimal? FrozenBalance { get; init; }
        public int? TransactionId { get; init; }
        public int? ReferenceId { get; init; }

        public static WalletOperationResult Ok(string message, decimal? newBalance = null, decimal? frozenBalance = null, int? transactionId = null, int? referenceId = null) =>
            new() { Success = true, Message = message, NewBalance = newBalance, FrozenBalance = frozenBalance, TransactionId = transactionId, ReferenceId = referenceId };

        public static WalletOperationResult Fail(string message) =>
            new() { Success = false, Message = message };
    }

    public sealed class TopupInitResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public int MaGiaoDichThanhToan { get; init; }
        public string MaGiaoDichCong { get; init; } = string.Empty;
        public decimal SoTien { get; init; }
        public string NoiDungChuyenKhoan { get; init; } = string.Empty;
    }

    /// <summary>
    /// Hợp đồng dịch vụ Ví VNĐ, Thanh toán VietQR, Ký quỹ Escrow, Quyết toán 80/20 và Rút tiền (Thành viên 5).
    /// </summary>
    public interface IWalletService
    {
        // --- 4 hàm lõi giao tiếp chung cho TV2 & TV4 ---
        Task<WalletOperationResult> TruTienMuaKhoaHocAsync(int maHocSinh, int maKhoaHoc, decimal soTien, CancellationToken ct = default);
        Task<WalletOperationResult> TamGiuTienDatLichAsync(int maHocSinh, int maDatLich, decimal soTien, CancellationToken ct = default);
        Task<WalletOperationResult> HoanTienHuyLichAsync(int maYeuCauHuy, int maDatLich, decimal soTienHoan, CancellationToken ct = default);
        Task<WalletOperationResult> QuyetToanBuoiHocAsync(int maDatLich, CancellationToken ct = default);

        // --- Nghiệp vụ Ví, Nạp tiền VietQR & Webhook ---
        Task<ViTien?> GetOrCreateWalletByUserIdAsync(int maNguoiDung, CancellationToken ct = default);
        Task<TopupInitResult> KhoiTaoNapTienVietQRAsync(int maNguoiDung, decimal soTien, string phuongThuc = "VietQR", CancellationToken ct = default);
        Task<WalletOperationResult> XacThucWebhookNapTienAsync(string maGiaoDichCong, decimal soTien, string? idempotencyKey = null, CancellationToken ct = default);

        // --- Nghiệp vụ Tài khoản Ngân hàng & Rút tiền (Giáo viên & Admin) ---
        Task<WalletOperationResult> ThemTaiKhoanNhanTienAsync(int maHoSoGiaoVien, string tenNganHang, string soTaiKhoan, string tenChuTaiKhoan, string? chiNhanh, bool macDinh, CancellationToken ct = default);
        Task<WalletOperationResult> DatTaiKhoanMacDinhAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, CancellationToken ct = default);
        Task<WalletOperationResult> XoaTaiKhoanNhanTienAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, CancellationToken ct = default);
        Task<WalletOperationResult> YeuCauRutTienAsync(int maHoSoGiaoVien, int maTaiKhoanNhanTien, decimal soTien, string? ghiChu = null, CancellationToken ct = default);
        Task<WalletOperationResult> DuyetLenhRutTienAsync(int maLenhRut, bool chapNhan, string? lyDoHoacGhiChu = null, CancellationToken ct = default);
    }
}
