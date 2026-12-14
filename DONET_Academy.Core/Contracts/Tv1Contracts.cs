using System.ComponentModel.DataAnnotations;

namespace DONET_Academy.Core.Contracts;

public static class Tv1Roles
{
    public const string Student = "HocSinh";
    public const string Teacher = "GiaoVien";
    public const string Admin = "Admin";
}
public sealed record LoginRequest([Required, MaxLength(150)] string Username, [Required, MaxLength(128)] string Password, [Required] string Role);
public sealed record RegisterRequest(
    [Required, StringLength(150)] string HoTen,
    [Required, EmailAddress, StringLength(150)] string Email,
    [Required, StringLength(20)] string SoDienThoai, // kiểm tra định dạng VN ở Tv1Validation.NormalizePhone
    [Required, StringLength(128, MinimumLength = 8)] string Password,
    [Required] string ConfirmPassword,
    [Required] string Role,
    int? MaKhoiLop = null, int? MaToHopMon = null, int? MaMonHoc = null,
    [StringLength(500)] string? BangCapChungChi = null,
    [StringLength(500)] string? UrlHoSo = null,
    [StringLength(1000)] string? GioiThieu = null);
public sealed record CurrentUserDto(int MaNguoiDung, int MaTaiKhoan, string HoTen, string Email, string Role, int? MaHoSoHocSinh, int? MaHoSoGiaoVien, bool TeacherApproved);
public sealed record ProfileDto(string HoTen, string? SoDienThoai, string? DiaChi, string? AnhDaiDien, DateTime? NgaySinh, string? GioiTinh, string Timezone);
public sealed record ChangePasswordRequest([Required] string OldPassword, [Required, StringLength(128, MinimumLength = 8)] string NewPassword, [Required] string ConfirmPassword);
public sealed record TeacherSubjectRequest(int MaMonHoc, [Required, StringLength(150)] string TrinhDo, [Range(1,100000000)] decimal GiaTienMoiGio);
public sealed record TeacherProfileRequest([Required, StringLength(500)] string BangCapChungChi, [Required, StringLength(500)] string UrlHoSo, [StringLength(1000)] string? GioiThieu);
public sealed record ReviewTeacherRequest(bool Approve, [StringLength(500)] string? Reason, DateTime? RetryAfter, bool Revoke = false, string? Version = null);
public sealed record LockAccountRequest(bool Locked, [StringLength(500)] string? Reason);
public sealed record PremiumPurchaseRequest(int PackageId, Guid RequestId, bool ReplaceExisting = false);
public sealed record CancelPremiumRequest(int PackageId, long ExpiryTicks);
public sealed record PremiumDto(int MaGoiPremium, string TenGoi, decimal GiaThang, int SoNgay, string? MoTa, string? UuDai);
public sealed record NotificationDto(int MaThongBao, string TieuDe, string NoiDung, string? LinkLienKet, DateTime NgayGui, bool DaDoc);
public sealed record AdminUserDto(int Id, string HoTen, string Email, string Role, bool Active, string? Reason, string[] Roles, bool? EmailConfirmed);
public sealed record TeacherReviewDto(int Id, string HoTen, string? BangCap, string? UrlHoSo, string Status, string? Reason, DateTime? RetryAfter, string[] Subjects, SubjectReviewDto[]? SubjectReviews, byte[]? RowVersion);
public sealed record SettingDto(string Khoa, string GiaTri, string? MoTa);
public sealed record LookupDto(int Id, string Name);
public sealed record RegistrationOptionsDto(List<LookupDto> Grades, List<LookupDto> Combinations, List<LookupDto> Subjects);
public sealed record AccessTokenDto(string AccessToken, long ExpiresIn);

public sealed record SubjectReviewDto(int Id, string Name, string Status, string? Qualification = null);

public sealed record EmailRequest([Required, EmailAddress, StringLength(150)] string Email);
public sealed record ConfirmEmailRequest([Required, EmailAddress] string Email,[Required] string Token);
public sealed record ResetPasswordRequest([Required, EmailAddress] string Email,[Required] string Token,[Required,StringLength(128,MinimumLength=8)] string NewPassword,[Required] string ConfirmPassword);

public sealed record PremiumStatusDto(int? MaGoiPremium, string? TenGoi, DateTime? NgayHetHanPremium, bool Active, decimal SoDuKhaDung);
public sealed record PremiumPurchaseDto(DateTime? NgayHetHanPremium, bool Replayed, decimal SoDuKhaDung);
public sealed record TeacherProfileStatusDto(string Status, string? BangCap, string? UrlHoSo, string? GioiThieu, string? Reason, DateTime? RetryAfter, bool CanResubmit, SubjectReviewDto[] Subjects);
public sealed record UnreadCountDto(int Unread);
public sealed record PremiumPackageRequest([Required,StringLength(100)] string TenGoi,[Range(1,100000000)] decimal GiaVND,[Range(1,3660)] int SoNgay,[StringLength(2000)] string? MoTa,[StringLength(2000)] string? UuDai);

public sealed record StudyHistoryDto(string? Grade, DateOnly[] Days, int Streak);
public sealed record AdminRoleDto(string Name, string? Description);
public sealed record UpdateRoleDescription([StringLength(250)] string? Description);
public sealed record AccountRoleChange(string Role, bool Grant, string Version, int? GradeId = null);
public sealed record AdminAccountDetails(int AccountId, string Name, string Email, bool? EmailConfirmed,
    string Timezone, int? StudentId, int? TeacherId, int? WalletId, decimal? Balance,
    string[] Roles, string? SessionVersion, StudyHistoryDto? Study, string? Premium, DateTime? PremiumUntil,
    int? Xp, string? Level);
