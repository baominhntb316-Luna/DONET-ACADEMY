using DONET_Academy.Core.Enums;

namespace DONET_Academy.Core.Contracts;

public record WalletSummaryDto(int MaViTien, int MaNguoiDung, string? HoTen, decimal SoDuKhaDung, decimal SoDuDongBang, DateTime NgayCapNhat);
public record LedgerDto(int MaGiaoDichVi, int MaViTien, decimal SoTien, decimal SoDuTruoc, decimal SoDuSau, LoaiGiaoDichVi LoaiGiaoDich, string? MoTa, DateTime NgayTao, TrangThaiGiaoDich TrangThai);
public record WalletLedgerDto(WalletSummaryDto Wallet, IReadOnlyList<LedgerDto> Ledger);
public record PaymentDetailDto(int MaGiaoDichThanhToan, int MaViTien, int MaNguoiDung, string? HoTen, string MaGiaoDichNgoai, string PhuongThuc, decimal SoTien, DateTime NgayTao, TrangThaiGiaoDich TrangThai);
public record CourseSourceDto(int MaKhoaHoc, string TenKhoaHoc, decimal GiaTien, DateTime NgayTao, bool DaPhatHanh);
public record BookingSourceDto(int MaDatLich, decimal GiaTien, DateTime ThoiGianDat, TrangThaiDatLich TrangThai);
public record RefundSourceDto(int MaYeuCauHuy, int MaDatLich, decimal SoTienDuocHoan, DateTime ThoiGianHuy, TrangThaiYeuCauHuy TrangThai);
public record PayoutSourceDto(int MaLenhRut, decimal SoTien, DateTime NgayYeuCau, DateTime? NgayXuLy, TrangThaiLenhRut TrangThai);
public record LedgerDetailDto(LedgerDto Ledger, PaymentDetailDto? Payment, CourseSourceDto? Course, BookingSourceDto? Booking, RefundSourceDto? Refund, PayoutSourceDto? Payout);
