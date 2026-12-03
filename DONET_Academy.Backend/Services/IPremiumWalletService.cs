namespace DONET_Academy.Backend.Services;

// TV5 triển khai bằng cùng scoped DbContext và transaction của PremiumService.
// true = mới ghi nợ; false = requestId đã xử lý (không gia hạn thêm).
// Phải kiểm tra số dư, lưu idempotency key bền vững, và throw khi thất bại.
// Không commit transaction riêng hoặc tự tạo DbContext.
public interface IPremiumWalletService
{
    Task<bool> TruTienMuaPremiumAsync(int maHocSinh, int maGoiPremium, decimal soTien, Guid requestId, CancellationToken ct);
}
