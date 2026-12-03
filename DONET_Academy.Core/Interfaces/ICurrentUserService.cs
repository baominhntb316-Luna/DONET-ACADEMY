namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng lấy định danh người dùng đang đăng nhập (MaNguoiDung / MaHoSoHocSinh / MaHoSoGiaoVien).
/// Đặt tại DONET_Academy.Core để cả Infrastructure và Backend đều sử dụng mà không bị vòng lặp tham chiếu.
/// </summary>
public interface ICurrentUserService
{
    int GetCurrentUserId();
    int GetCurrentStudentId();
    int GetCurrentTeacherId();
}
