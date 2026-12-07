using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Academic;

/// <summary>
/// TV2 — API quản trị học thuật (chỉ Admin): khối lớp, môn học, tổ hợp môn, khóa học/chương/bài,
/// theo dõi học viên của khóa học và lượt hỏi AI theo ngày.
/// </summary>
[ApiController, Route("api/admin/academic"), Authorize(Roles = AppRoles.Admin)]
public sealed class AdminAcademicController(IAdminAcademicService admin) : AcademicControllerBase
{
    private static readonly SaveGradeRequest EmptyGrade = new(null, 0);
    private static readonly SaveSubjectRequest EmptySubject = new(null, null, null, null, null);
    private static readonly SaveDefaultCombinationRequest EmptyCombination = new(null, null, null);
    private static readonly SaveCourseRequest EmptyCourse = new(null, null, 0, null, 0, null);
    private static readonly SaveChapterRequest EmptyChapter = new(null, null);
    private static readonly SaveLessonRequest EmptyLesson = new(null, null, null, 0, null, false);

    // ── Khối lớp ──
    [HttpGet("grades")]
    public async Task<ActionResult<List<AdminGradeDto>>> GetGrades(CancellationToken ct) => Ok(await admin.GetGradesAsync(ct));

    [HttpPost("grades")]
    public async Task<IActionResult> CreateGrade([FromBody] SaveGradeRequest? request, CancellationToken ct) =>
        FromResult(await admin.CreateGradeAsync(request ?? EmptyGrade, ct));

    [HttpPut("grades/{id:int}")]
    public async Task<IActionResult> UpdateGrade(int id, [FromBody] SaveGradeRequest? request, CancellationToken ct) =>
        FromResult(await admin.UpdateGradeAsync(id, request ?? EmptyGrade, ct));

    [HttpDelete("grades/{id:int}")]
    public async Task<IActionResult> DeleteGrade(int id, CancellationToken ct) => FromMessage(await admin.DeleteGradeAsync(id, ct));

    // ── Môn học ──
    [HttpGet("subjects")]
    public async Task<ActionResult<List<AdminSubjectDto>>> GetSubjects(CancellationToken ct) => Ok(await admin.GetSubjectsAsync(ct));

    [HttpPost("subjects")]
    public async Task<IActionResult> CreateSubject([FromBody] SaveSubjectRequest? request, CancellationToken ct) =>
        FromResult(await admin.CreateSubjectAsync(request ?? EmptySubject, ct));

    [HttpPut("subjects/{id:int}")]
    public async Task<IActionResult> UpdateSubject(int id, [FromBody] SaveSubjectRequest? request, CancellationToken ct) =>
        FromResult(await admin.UpdateSubjectAsync(id, request ?? EmptySubject, ct));

    [HttpPut("subjects/{id:int}/status")]
    public async Task<IActionResult> SetSubjectStatus(int id, [FromBody] SetStatusRequest request, CancellationToken ct) =>
        FromMessage(await admin.SetSubjectStatusAsync(id, request.TrangThai, ct));

    [HttpDelete("subjects/{id:int}")]
    public async Task<IActionResult> DeleteSubject(int id, CancellationToken ct) => FromMessage(await admin.DeleteSubjectAsync(id, ct));

    // ── Tổ hợp môn ──
    /// <param name="loai">MacDinh (mặc định) hoặc TuTao (học sinh tự tạo — chỉ xem).</param>
    [HttpGet("combinations")]
    public async Task<ActionResult<List<AdminCombinationDto>>> GetCombinations(string? loai, CancellationToken ct) =>
        Ok(await admin.GetCombinationsAsync(string.Equals(loai, "TuTao", StringComparison.OrdinalIgnoreCase), ct));

    [HttpPost("combinations")]
    public async Task<IActionResult> CreateCombination([FromBody] SaveDefaultCombinationRequest? request, CancellationToken ct) =>
        FromResult(await admin.CreateDefaultCombinationAsync(request ?? EmptyCombination, ct));

    [HttpPut("combinations/{id:int}")]
    public async Task<IActionResult> UpdateCombination(int id, [FromBody] SaveDefaultCombinationRequest? request, CancellationToken ct) =>
        FromResult(await admin.UpdateDefaultCombinationAsync(id, request ?? EmptyCombination, ct));

    [HttpPut("combinations/{id:int}/status")]
    public async Task<IActionResult> SetCombinationStatus(int id, [FromBody] SetStatusRequest request, CancellationToken ct) =>
        FromMessage(await admin.SetDefaultCombinationStatusAsync(id, request.TrangThai, ct));

    [HttpDelete("combinations/{id:int}")]
    public async Task<IActionResult> DeleteCombination(int id, CancellationToken ct) => FromMessage(await admin.DeleteDefaultCombinationAsync(id, ct));

    [HttpGet("combinations/{id:int}/students")]
    public async Task<IActionResult> GetCombinationStudents(int id, CancellationToken ct) =>
        FromResult(await admin.GetCombinationStudentsAsync(id, ct));

    // ── Khóa học ──
    [HttpGet("courses")]
    public async Task<ActionResult<List<AdminCourseListItemDto>>> GetCourses(CancellationToken ct) => Ok(await admin.GetCoursesAsync(ct));

    [HttpGet("courses/{id:int}")]
    public async Task<IActionResult> GetCourse(int id, CancellationToken ct) => FromResult(await admin.GetCourseAsync(id, ct));

    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse([FromBody] SaveCourseRequest? request, CancellationToken ct) =>
        FromResult(await admin.CreateCourseAsync(request ?? EmptyCourse, ct));

    [HttpPut("courses/{id:int}")]
    public async Task<IActionResult> UpdateCourse(int id, [FromBody] SaveCourseRequest? request, CancellationToken ct) =>
        FromResult(await admin.UpdateCourseAsync(id, request ?? EmptyCourse, ct));

    [HttpPut("courses/{id:int}/publish")]
    public async Task<IActionResult> SetCoursePublish(int id, [FromBody] SetPublishRequest request, CancellationToken ct) =>
        FromMessage(await admin.SetCoursePublishAsync(id, request.DaPhatHanh, ct));

    [HttpDelete("courses/{id:int}")]
    public async Task<IActionResult> DeleteCourse(int id, CancellationToken ct) => FromMessage(await admin.DeleteCourseAsync(id, ct));

    [HttpGet("courses/{id:int}/enrollments")]
    public async Task<IActionResult> GetEnrollments(int id, CancellationToken ct) => FromResult(await admin.GetEnrollmentsAsync(id, ct));

    // ── Chương ──
    [HttpPost("courses/{id:int}/chapters")]
    public async Task<IActionResult> CreateChapter(int id, [FromBody] SaveChapterRequest? request, CancellationToken ct) =>
        FromResult(await admin.CreateChapterAsync(id, request ?? EmptyChapter, ct));

    [HttpPut("chapters/{id:int}")]
    public async Task<IActionResult> UpdateChapter(int id, [FromBody] SaveChapterRequest? request, CancellationToken ct) =>
        FromResult(await admin.UpdateChapterAsync(id, request ?? EmptyChapter, ct));

    [HttpDelete("chapters/{id:int}")]
    public async Task<IActionResult> DeleteChapter(int id, CancellationToken ct) => FromMessage(await admin.DeleteChapterAsync(id, ct));

    // ── Bài học ──
    [HttpPost("chapters/{id:int}/lessons")]
    public async Task<IActionResult> CreateLesson(int id, [FromBody] SaveLessonRequest? request, CancellationToken ct) =>
        FromResult(await admin.CreateLessonAsync(id, request ?? EmptyLesson, ct));

    [HttpPut("lessons/{id:int}")]
    public async Task<IActionResult> UpdateLesson(int id, [FromBody] SaveLessonRequest? request, CancellationToken ct) =>
        FromResult(await admin.UpdateLessonAsync(id, request ?? EmptyLesson, ct));

    [HttpDelete("lessons/{id:int}")]
    public async Task<IActionResult> DeleteLesson(int id, CancellationToken ct) => FromMessage(await admin.DeleteLessonAsync(id, ct));

    // ── Lượt hỏi AI theo ngày (giờ VN) ──
    [HttpGet("ai-usage")]
    public async Task<ActionResult<AdminAiUsagePageDto>> GetAiUsage(DateTime? tuNgay, DateTime? denNgay, string? q, CancellationToken ct) =>
        Ok(await admin.GetAiUsageAsync(tuNgay, denNgay, q, ct));
}
