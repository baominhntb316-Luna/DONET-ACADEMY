using DONET_Academy.Core.Contracts;

namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng kiểm tra giáo viên đủ điều kiện mở ca dạy và nhận đặt lịch (hồ sơ đã duyệt, môn đã duyệt, tài khoản đang mở).
/// TV4 gọi hàm này khi mở ca rảnh và xác nhận đặt lịch 1-1.
/// </summary>
public interface ITeacherEligibilityService
{
    Task<bool> CanTeachAsync(int maHoSoGiaoVien, int maMonHoc, CancellationToken ct = default);
    Task<List<LookupDto>> TeachingSubjectsAsync(int teacherId, CancellationToken ct = default);
}
