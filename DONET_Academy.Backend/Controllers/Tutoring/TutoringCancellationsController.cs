using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tutoring;

[ApiController, Route("api/tutoring/cancellations")]
public sealed class TutoringCancellationsController(
    ICancellationService cancellationService,
    ICurrentUserService currentUser) : ControllerBase
{
    private string CurrentRole =>
        User.IsInRole(AppRoles.Admin) ? AppRoles.Admin :
        User.IsInRole(AppRoles.Teacher) ? AppRoles.Teacher :
        AppRoles.Student;

    [HttpGet("policy"), AllowAnonymous]
    public async Task<IActionResult> GetActivePolicy(CancellationToken ct) =>
        Ok(await cancellationService.GetActivePolicyAsync(ct));

    [HttpGet("admin/policies"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetPolicyHistory(CancellationToken ct) =>
        Ok(await cancellationService.GetPolicyHistoryAsync(ct));

    [HttpPost, Authorize]
    public async Task<IActionResult> RequestCancellation([FromBody] CreateCancellationRequest request, CancellationToken ct)
    {
        var res = await cancellationService.RequestCancellationAsync(currentUser.GetCurrentUserId(), CurrentRole, request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpGet("admin"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAllForAdmin([FromQuery] string? status, CancellationToken ct) =>
        Ok(await cancellationService.GetAllCancellationsAsync(status, ct));

    [HttpPut("admin/{id:int}/review"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ReviewCancellation(int id, [FromBody] ReviewCancellationRequest request, CancellationToken ct)
    {
        var res = await cancellationService.ReviewCancellationAsync(currentUser.GetCurrentUserId(), id, request, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPut("admin/policy"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> UpdatePolicy([FromBody] UpdateCancelPolicyRequest request, CancellationToken ct)
    {
        var res = await cancellationService.UpdatePolicyAsync(request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }
}
