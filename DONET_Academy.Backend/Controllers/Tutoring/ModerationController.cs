using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tutoring;

[ApiController, Route("api/moderation"), Authorize(Roles = AppRoles.Admin)]
public sealed class ModerationController(
    ICommunityService communityService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("reports")]
    public async Task<IActionResult> GetReports([FromQuery] string? status, CancellationToken ct) =>
        Ok(await communityService.GetReportsForAdminAsync(status, ct));

    [HttpPut("reports/{id:int}/resolve")]
    public async Task<IActionResult> ResolveReport(int id, [FromBody] ResolveReportRequest request, CancellationToken ct)
    {
        var res = await communityService.ResolveReportAsync(currentUser.GetCurrentUserId(), id, request, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }
}
