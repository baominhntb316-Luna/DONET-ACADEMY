using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tutoring;

[ApiController, Route("api/tutoring")]
public sealed class TutoringScheduleController(
    ITutoringService tutoringService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("tutors"), AllowAnonymous]
    public async Task<IActionResult> GetTutors(
        [FromQuery] int? maMonHoc,
        [FromQuery] string? search,
        [FromQuery] decimal? maxPrice,
        CancellationToken ct) =>
        Ok(await tutoringService.GetApprovedTutorsAsync(maMonHoc, search, maxPrice, ct));

    [HttpGet("schedule/my"), Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> GetMySchedule(CancellationToken ct) =>
        Ok(await tutoringService.GetTeacherScheduleAsync(currentUser.GetCurrentTeacherId(), ct));

    [HttpGet("schedule/admin"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAdminSchedule(
        [FromQuery] int? teacherId,
        [FromQuery] int? subjectId,
        [FromQuery] string? status,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken ct) =>
        Ok(await tutoringService.GetAdminSlotsAsync(teacherId, subjectId, status, fromUtc, toUtc, ct));

    [HttpPost("schedule"), Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> CreateSlot([FromBody] CreateSlotRequest request, CancellationToken ct)
    {
        var res = await tutoringService.CreateSlotAsync(currentUser.GetCurrentTeacherId(), request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPut("schedule/{id:int}"), Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> UpdateSlot(int id, [FromBody] UpdateSlotRequest request, CancellationToken ct)
    {
        var res = await tutoringService.UpdateSlotAsync(currentUser.GetCurrentTeacherId(), id, request, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpDelete("schedule/{id:int}"), Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> DeleteSlot(int id, CancellationToken ct)
    {
        var res = await tutoringService.DeleteSlotAsync(currentUser.GetCurrentTeacherId(), id, ct);
        return res.Success ? Ok(new ApiMessageDto(res.Message)) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }
}
