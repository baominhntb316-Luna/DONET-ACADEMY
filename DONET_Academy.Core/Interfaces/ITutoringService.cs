using DONET_Academy.Core.Contracts;

namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ Gia sư 1-1: Lịch rảnh, Đặt lịch + Escrow, Phiên học 1-1, Hủy 48h & Đánh giá (TV4).
/// </summary>
public interface ITutoringService
{
    // Module 5: Tìm gia sư & Quản lý lịch rảnh
    Task<List<TutorListItemDto>> GetApprovedTutorsAsync(int? maMonHoc = null, string? search = null, decimal? maxPrice = null, CancellationToken ct = default);
    Task<TeacherSchedulePageDto> GetTeacherScheduleAsync(int maHoSoGiaoVien, CancellationToken ct = default);
    Task<Tv4ServiceResult<SlotDto>> CreateSlotAsync(int maHoSoGiaoVien, CreateSlotRequest request, CancellationToken ct = default);
    Task<Tv4ServiceResult<SlotDto>> UpdateSlotAsync(int maHoSoGiaoVien, int maLichRanh, UpdateSlotRequest request, CancellationToken ct = default);
    Task<Tv4ServiceResult<bool>> DeleteSlotAsync(int maHoSoGiaoVien, int maLichRanh, CancellationToken ct = default);

    // Module 5: Đặt lịch 1-1
    Task<Tv4ServiceResult<BookingConfirmDto>> GetSlotForBookingAsync(int maLichRanh, CancellationToken ct = default);
    Task<Tv4ServiceResult<BookingDto>> BookSlotAsync(int maHoSoHocSinh, CreateBookingRequest request, CancellationToken ct = default);
    Task<List<BookingDto>> GetMyBookingsAsync(int maNguoiDung, string role, CancellationToken ct = default);

    // Module 6: Phiên học 1-1 & Nghiệm thu
    Task<List<SessionDto>> GetMySessionsAsync(int maNguoiDung, string role, CancellationToken ct = default);
    Task<Tv4ServiceResult<SessionDto>> GetSessionByIdAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default);
    Task<Tv4ServiceResult<SessionDto>> JoinSessionAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default);
    Task<Tv4ServiceResult<SessionDto>> LeaveSessionAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default);
    Task<Tv4ServiceResult<SessionDto>> CompleteSessionAsync(int maNguoiDung, string role, int maPhienHoc, CompleteSessionRequest request, CancellationToken ct = default);
    Task<int> AutoCompleteOverdueSessionsAsync(CancellationToken ct = default);

    // Module 8: Đánh giá buổi học
    Task<Tv4ServiceResult<ReviewDto>> CreateReviewAsync(int maHoSoHocSinh, CreateReviewRequest request, CancellationToken ct = default);
    Task<List<ReviewDto>> GetTeacherReviewsAsync(int maHoSoGiaoVien, CancellationToken ct = default);
}

public interface ICancellationService
{
    Task<CancelPolicyDto> GetActivePolicyAsync(CancellationToken ct = default);
    Task<Tv4ServiceResult<CancelPolicyDto>> UpdatePolicyAsync(UpdateCancelPolicyRequest request, CancellationToken ct = default);
    Task<Tv4ServiceResult<CancellationDto>> RequestCancellationAsync(int maNguoiDung, string role, CreateCancellationRequest request, CancellationToken ct = default);
    Task<List<CancellationDto>> GetAllCancellationsAsync(string? statusFilter = null, CancellationToken ct = default);
    Task<Tv4ServiceResult<CancellationDto>> ReviewCancellationAsync(int adminUserId, int maYeuCauHuy, ReviewCancellationRequest request, CancellationToken ct = default);
}
