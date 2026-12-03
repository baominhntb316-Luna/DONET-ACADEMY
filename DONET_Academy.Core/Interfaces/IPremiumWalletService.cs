namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng trừ tiền mua Gói Premium.
/// Implementation trong Infrastructure dùng chung scoped DbContext và transaction của caller; TV5 có thể thay thế khi tích hợp.
/// Chỉ stage thay đổi, caller SaveChanges cùng với gia hạn; không tự commit.
/// true = chuẩn bị ghi nợ mới; false = requestId đã xử lý trước đó (idempotent replay, không gia hạn thêm).
/// </summary>
public interface IPremiumWalletService
{
    Task<bool> TruTienMuaPremiumAsync(int maHocSinh, int maGoiPremium, decimal soTien, Guid requestId, CancellationToken ct = default);
}
