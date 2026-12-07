using DONET_Academy.Core.Contracts;

namespace DONET_Academy.Core.Interfaces;

/// <summary>TV2 — nghiệp vụ quản trị học thuật dành cho Admin.</summary>
public interface IAdminAcademicService
{
    Task<List<AdminGradeDto>> GetGradesAsync(CancellationToken ct = default);
    Task<ServiceResult<AdminGradeDto>> CreateGradeAsync(SaveGradeRequest request, CancellationToken ct = default);
    Task<ServiceResult<AdminGradeDto>> UpdateGradeAsync(int maKhoiLop, SaveGradeRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteGradeAsync(int maKhoiLop, CancellationToken ct = default);

    Task<List<AdminSubjectDto>> GetSubjectsAsync(CancellationToken ct = default);
    Task<ServiceResult<AdminSubjectDto>> CreateSubjectAsync(SaveSubjectRequest request, CancellationToken ct = default);
    Task<ServiceResult<AdminSubjectDto>> UpdateSubjectAsync(int maMonHoc, SaveSubjectRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> SetSubjectStatusAsync(int maMonHoc, bool trangThai, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteSubjectAsync(int maMonHoc, CancellationToken ct = default);

    Task<List<AdminCombinationDto>> GetCombinationsAsync(bool laTuTao, CancellationToken ct = default);
    Task<ServiceResult<AdminCombinationDto>> CreateDefaultCombinationAsync(SaveDefaultCombinationRequest request, CancellationToken ct = default);
    Task<ServiceResult<AdminCombinationDto>> UpdateDefaultCombinationAsync(int maToHopMon, SaveDefaultCombinationRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> SetDefaultCombinationStatusAsync(int maToHopMon, bool trangThai, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteDefaultCombinationAsync(int maToHopMon, CancellationToken ct = default);
    Task<ServiceResult<List<AdminCombinationStudentDto>>> GetCombinationStudentsAsync(int maToHopMon, CancellationToken ct = default);

    Task<List<AdminCourseListItemDto>> GetCoursesAsync(CancellationToken ct = default);
    Task<ServiceResult<AdminCourseDetailDto>> GetCourseAsync(int maKhoaHoc, CancellationToken ct = default);
    Task<ServiceResult<AdminCourseDetailDto>> CreateCourseAsync(SaveCourseRequest request, CancellationToken ct = default);
    Task<ServiceResult<AdminCourseDetailDto>> UpdateCourseAsync(int maKhoaHoc, SaveCourseRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> SetCoursePublishAsync(int maKhoaHoc, bool daPhatHanh, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteCourseAsync(int maKhoaHoc, CancellationToken ct = default);
    Task<ServiceResult<AdminChapterDto>> CreateChapterAsync(int maKhoaHoc, SaveChapterRequest request, CancellationToken ct = default);
    Task<ServiceResult<AdminChapterDto>> UpdateChapterAsync(int maChuongHoc, SaveChapterRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteChapterAsync(int maChuongHoc, CancellationToken ct = default);
    Task<ServiceResult<AdminLessonDto>> CreateLessonAsync(int maChuongHoc, SaveLessonRequest request, CancellationToken ct = default);
    Task<ServiceResult<AdminLessonDto>> UpdateLessonAsync(int maBaiHoc, SaveLessonRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteLessonAsync(int maBaiHoc, CancellationToken ct = default);
    Task<ServiceResult<AdminCourseEnrollmentsDto>> GetEnrollmentsAsync(int maKhoaHoc, CancellationToken ct = default);

    Task<AdminAiUsagePageDto> GetAiUsageAsync(DateTime? tuNgay, DateTime? denNgay, string? timKiem, CancellationToken ct = default);
}
