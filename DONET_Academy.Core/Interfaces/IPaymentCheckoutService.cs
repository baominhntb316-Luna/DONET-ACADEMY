using DONET_Academy.Core.Contracts;

namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ Checkout thanh toán Demo/Sandbox (VNPAY QR/ATM, Thẻ quốc tế, MoMo, Ví nội bộ).
/// Tách biệt khỏi IWalletService để không ảnh hưởng code cũ.
/// </summary>
public interface IPaymentCheckoutService
{
    Task<CheckoutSummaryDto?> GetCheckoutSummaryAsync(
        int maNguoiDung,
        int maHoSoHocSinh,
        string orderType,
        int? itemId,
        decimal? topupAmount,
        CancellationToken ct = default);

    Task<CheckoutSessionDto> CreateCheckoutAsync(
        int maNguoiDung,
        int maHoSoHocSinh,
        CreateCheckoutRequest request,
        CancellationToken ct = default);

    Task<CheckoutSessionDto?> GetSessionAsync(
        int maNguoiDung,
        string transactionCode,
        CancellationToken ct = default);

    Task<CheckoutResultDto> ConfirmDemoAsync(
        int maNguoiDung,
        int maHoSoHocSinh,
        ConfirmCheckoutDemoRequest request,
        CancellationToken ct = default);
}
