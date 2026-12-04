using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tv2;

/// <summary>TV2 — Trợ lý AI Tutor & quota ngày (chỉ Học sinh).</summary>
[ApiController, Route("api/academic/ai-tutor"), Authorize(Roles = Tv1Roles.Student)]
public sealed class AcademicAiTutorController(IAiTutorService aiTutor, ICurrentUserService currentUser) : Tv2ControllerBase
{
    [HttpGet("quota")]
    public async Task<ActionResult<AiQuotaDto>> GetQuota(CancellationToken ct) =>
        Ok(await aiTutor.GetQuotaAsync(currentUser.GetCurrentStudentId(), ct));

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskAiTutorRequest request, CancellationToken ct) =>
        FromResult(await aiTutor.AskAsync(currentUser.GetCurrentStudentId(), request, ct));
}
