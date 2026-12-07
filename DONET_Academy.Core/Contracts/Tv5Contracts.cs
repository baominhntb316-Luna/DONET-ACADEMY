using System.ComponentModel.DataAnnotations;
using DONET_Academy.Core.Entities;
namespace DONET_Academy.Core.Contracts;
public sealed record TopupRequest([Range(10000,100000000)] decimal Amount);
public sealed record DemoTopupRequest([Required,StringLength(100)] string MaGiaoDichCong, [Range(10000,100000000)] decimal Amount);
public sealed record BankRequest([Required,StringLength(100)] string TenNganHang,[Required,StringLength(50)] string SoTaiKhoan,[Required,StringLength(150)] string TenChuTaiKhoan,[StringLength(150)] string? ChiNhanh,bool MacDinh=true);
public sealed record PayoutRequest(int MaTaiKhoanNhanTien,[Range(50000,100000000)] decimal SoTien,[StringLength(250)] string? GhiChu);
public sealed record PayoutReviewRequest(bool Approve,[StringLength(250)] string? Note);
public sealed record StudentWalletDto(ViTien? Wallet,List<KhoanTamGiu> Escrow,bool DemoEnabled);
public sealed record TeacherWalletDto(ViTien? Wallet,HoSoGiaoVien? Teacher,List<TaiKhoanNhanTien> BankAccounts,List<LenhRutTien> Payouts,List<PhanChiaDoanhThu> Splits,double CommissionRate,bool DemoEnabled,List<KhoanTamGiu>? Escrow = null);
public sealed record CommissionPolicyRequest(
    [Required, StringLength(100)] string Name,
    [Range(0,100)] decimal TeacherPercent,
    [Range(0,100)] decimal PlatformPercent,
    DateTime Start, DateTime? End, bool Enabled = true);
