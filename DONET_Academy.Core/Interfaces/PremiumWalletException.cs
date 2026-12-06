namespace DONET_Academy.Core.Interfaces;

// Lỗi nghiệp vụ có thể hiển thị; không trả exception SQL về client.
public sealed class PremiumWalletException(string message) : Exception(message);
