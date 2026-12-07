using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Academic;

/// <summary>TV2 — Khóa học tri thức, mua khóa học, vào học & tiến độ (chỉ Học sinh).</summary>
[ApiController, Route("api/academic"), Authorize(Roles = AppRoles.Student)]
public sealed class AcademicCoursesController(ICourseService courses, ICurrentUserService currentUser) : AcademicControllerBase
{
    [HttpGet("courses")]
    public async Task<ActionResult<CourseCatalogDto>> GetCatalog(int? maMonHoc, int? maKhoiLop, bool chiKhoaCuaToi, bool chiYeuThich = false, int? maToHop = null,
        string? tuKhoa = null, string? sapXep = null, CancellationToken ct = default) =>
        Ok(await courses.GetCatalogAsync(currentUser.GetCurrentStudentId(), maMonHoc, maKhoiLop, chiKhoaCuaToi, chiYeuThich, maToHop, tuKhoa, sapXep, ct));

    [HttpGet("courses/{id:int}")]
    public async Task<IActionResult> GetDetail(int id, CancellationToken ct) =>
        FromResult(await courses.GetDetailAsync(currentUser.GetCurrentStudentId(), id, ct));

    [HttpPost("courses/{id:int}/purchase")]
    public async Task<IActionResult> Purchase(int id, CancellationToken ct) =>
        FromResult(await courses.PurchaseAsync(currentUser.GetCurrentStudentId(), id, ct));

    [HttpPost("courses/{id:int}/favorite")]
    public async Task<IActionResult> ToggleFavorite(int id, CancellationToken ct) =>
        FromResult(await courses.ToggleFavoriteAsync(currentUser.GetCurrentStudentId(), id, ct));

    [HttpGet("lessons/{id:int}")]
    public async Task<IActionResult> GetLesson(int id, CancellationToken ct) =>
        FromResult(await courses.GetLessonAsync(currentUser.GetCurrentStudentId(), id, ct));

    [HttpPost("lessons/{id:int}/complete")]
    public async Task<IActionResult> CompleteLesson(int id, [FromBody] CompleteLessonRequest? request, CancellationToken ct) =>
        FromResult(await courses.CompleteLessonAsync(currentUser.GetCurrentStudentId(), id, request?.ThoiGianHocGiay, ct));
}
