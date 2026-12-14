using System.ComponentModel.DataAnnotations;

namespace DONET_Academy.Core.Contracts;

public static class PaymentMethods
{
    public const string VnpayQr = "VNPAY_QR";
    public const string VnpayAtm = "VNPAY_ATM";
    public const string CardIntl = "CARD_INTL";
    public const string MoMo = "MOMO";
    public const string InternalWallet = "INTERNAL_WALLET";

    public static bool IsExternal(string? method) =>
        method is VnpayQr or VnpayAtm or CardIntl or MoMo;

    public static bool IsValid(string? method) =>
        method is VnpayQr or VnpayAtm or CardIntl or MoMo or InternalWallet;

    public static string DisplayName(string? method) => method switch
    {
        VnpayQr => "VNPAY QR",
        VnpayAtm => "VNPAY ATM nội địa",
        CardIntl => "Thẻ quốc tế (Visa/Mastercard)",
        MoMo => "Ví MoMo",
        InternalWallet => "Ví nội bộ DONET (ViTien)",
        _ => method ?? "Không xác định"
    };
}

public static class CheckoutOrderTypes
{
    public const string Topup = "topup";
    public const string Course = "course";
    public const string Premium = "premium";

    public static bool IsValid(string? type) =>
        type is Topup or Course or Premium;
}

public sealed record CheckoutSummaryDto(
    string OrderType,
    int? ItemId,
    string ItemTitle,
    string ItemDescription,
    decimal Amount,
    decimal CurrentWalletBalance,
    bool SandboxEnabled,
    bool HasSandboxKeys,
    bool AlreadyOwnedOrActive);

public sealed class CreateCheckoutRequest
{
    [Required]
    public string OrderType { get; set; } = CheckoutOrderTypes.Topup;
    public int? ItemId { get; set; }
    [Range(10000, 100000000)]
    public decimal? TopupAmount { get; set; }
    [Required]
    public string PaymentMethod { get; set; } = PaymentMethods.VnpayQr;
    [StringLength(30)]
    public string? CardNumber { get; set; }
    [StringLength(10)]
    public string? CardExpiry { get; set; }
    [StringLength(4)]
    public string? CardCvv { get; set; }
    public bool ReplaceExistingPremium { get; set; }
    public Guid RequestId { get; set; } = Guid.NewGuid();
}

public sealed record CheckoutSessionDto(
    bool Success,
    string Message,
    bool IsImmediateCompleted,
    bool IsConflict,
    string TransactionCode,
    string OrderType,
    int? ItemId,
    string ItemTitle,
    string PaymentMethod,
    string PaymentMethodName,
    decimal Amount,
    string Status,
    decimal CurrentWalletBalance,
    string? MaskedCard,
    string? QrContent,
    DateTime CreatedAtUtc);

public sealed class ConfirmCheckoutDemoRequest
{
    [Required, StringLength(100)]
    public string TransactionCode { get; set; } = string.Empty;
    public bool SimulateSuccess { get; set; } = true;
    [StringLength(250)]
    public string? FailureReason { get; set; }
}

public sealed record CheckoutResultDto(
    bool Success,
    bool IsConflict,
    bool IsIdempotentReplay,
    string Message,
    string TransactionCode,
    string OrderType,
    int? ItemId,
    string ItemTitle,
    string PaymentMethod,
    string PaymentMethodName,
    decimal Amount,
    string Status,
    decimal NewWalletBalance,
    int? LedgerId);
