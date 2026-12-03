namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng trừ tiền mua Gói Premium.
/// TV5 hiện thực trong Infrastructure dùng chung scoped DbContext và transaction của caller.
/// true = ghi nợ mới; false = requestId đã xử lý trước đó (idempotent replay, không gia hạn thêm).
/// </summary>
public interface IPremiumWalletService
{
    Task<bool> TruTienMuaPremiumAsync(int maHocSinh, int maGoiPremium, decimal soTien, Guid requestId, CancellationToken ct = default);
}
