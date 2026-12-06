using System.Security.Claims;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tv4;

[ApiController, Route("api/tutoring/sessions"), Authorize]
public sealed class TutoringSessionsController(
    ITutoringService tutoringService,
    ICurrentUserService currentUser) : ControllerBase
{
    private string CurrentRole =>
        User.IsInRole(Tv1Roles.Admin) ? Tv1Roles.Admin :
        User.IsInRole(Tv1Roles.Teacher) ? Tv1Roles.Teacher :
        Tv1Roles.Student;

    [HttpGet("my")]
    public async Task<IActionResult> GetMySessions(CancellationToken ct) =>
        Ok(await tutoringService.GetMySessionsAsync(currentUser.GetCurrentUserId(), CurrentRole, ct));

    [HttpGet("admin"), Authorize(Roles = Tv1Roles.Admin)]
    public async Task<IActionResult> GetAdminSessions(
        [FromQuery] int? maDatLich,
        [FromQuery] int? teacherId,
        [FromQuery] int? studentId,
        [FromQuery] string? status,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken ct) =>
        Ok(await tutoringService.GetAdminSessionsAsync(maDatLich, teacherId, studentId, status, fromUtc, toUtc, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSession(int id, CancellationToken ct)
    {
        var res = await tutoringService.GetSessionByIdAsync(currentUser.GetCurrentUserId(), CurrentRole, id, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("{id:int}/join")]
    public async Task<IActionResult> JoinSession(int id, CancellationToken ct)
    {
        var res = await tutoringService.JoinSessionAsync(currentUser.GetCurrentUserId(), CurrentRole, id, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("{id:int}/leave")]
    public async Task<IActionResult> LeaveSession(int id, [FromQuery] string? mode, CancellationToken ct)
    {
        var isExplicitExit = !string.Equals(mode, "unload", StringComparison.OrdinalIgnoreCase);
        var res = await tutoringService.LeaveSessionAsync(currentUser.GetCurrentUserId(), CurrentRole, id, isExplicitExit, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("{id:int}/keep-alive")]
    public async Task<IActionResult> KeepAliveSession(int id, CancellationToken ct)
    {
        var res = await tutoringService.KeepAliveSessionAsync(currentUser.GetCurrentUserId(), CurrentRole, id, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> CompleteSession(int id, [FromBody] CompleteSessionRequest? request, CancellationToken ct)
    {
        var res = await tutoringService.CompleteSessionAsync(currentUser.GetCurrentUserId(), CurrentRole, id, request ?? new CompleteSessionRequest(null), ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }
}
