using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tutoring;

[ApiController, Route("api/tutoring/reviews")]
public sealed class TutoringReviewsController(
    ITutoringService tutoringService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost, Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> CreateReview([FromBody] CreateReviewRequest request, CancellationToken ct)
    {
        var res = await tutoringService.CreateReviewAsync(currentUser.GetCurrentStudentId(), request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpGet("teacher/{teacherId:int}"), AllowAnonymous]
    public async Task<IActionResult> GetTeacherReviews(int teacherId, CancellationToken ct) =>
        Ok(await tutoringService.GetTeacherReviewsAsync(teacherId, ct));

    [HttpGet("admin"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAdminReviews(
        [FromQuery] int? maDatLich,
        [FromQuery] int? teacherId,
        [FromQuery] int? studentId,
        [FromQuery] int? minStars,
        [FromQuery] int? maxStars,
        CancellationToken ct) =>
        Ok(await tutoringService.GetAdminReviewsAsync(maDatLich, teacherId, studentId, minStars, maxStars, ct));
}
