using System.Security.Claims;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tutoring;

[ApiController, Route("api/tutoring/bookings"), Authorize]
public sealed class TutoringBookingsController(
    ITutoringService tutoringService,
    ICurrentUserService currentUser) : ControllerBase
{
    private string CurrentRole =>
        User.IsInRole(AppRoles.Admin) ? AppRoles.Admin :
        User.IsInRole(AppRoles.Teacher) ? AppRoles.Teacher :
        AppRoles.Student;

    [HttpGet("my")]
    public async Task<IActionResult> GetMyBookings(CancellationToken ct) =>
        Ok(await tutoringService.GetMyBookingsAsync(currentUser.GetCurrentUserId(), CurrentRole, ct));

    [HttpGet("admin"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAdminBookings(
        [FromQuery] int? teacherId,
        [FromQuery] int? studentId,
        [FromQuery] string? status,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken ct) =>
        Ok(await tutoringService.GetAdminBookingsAsync(teacherId, studentId, status, fromUtc, toUtc, ct));

    [HttpGet("slot/{slotId:int}"), Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> GetSlotForBooking(int slotId, CancellationToken ct)
    {
        var res = await tutoringService.GetSlotForBookingAsync(slotId, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost, Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> BookSlot([FromBody] CreateBookingRequest request, CancellationToken ct)
    {
        var res = await tutoringService.BookSlotAsync(currentUser.GetCurrentStudentId(), request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }
}
