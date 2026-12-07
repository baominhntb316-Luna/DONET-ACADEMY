using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Academic;

/// <summary>TV2 — Trợ lý AI Tutor & quota ngày (chỉ Học sinh).</summary>
[ApiController, Route("api/academic/ai-tutor"), Authorize(Roles = AppRoles.Student)]
public sealed class AcademicAiTutorController(IAiTutorService aiTutor, ICurrentUserService currentUser) : AcademicControllerBase
{
    [HttpGet("quota")]
    public async Task<ActionResult<AiQuotaDto>> GetQuota(CancellationToken ct) =>
        Ok(await aiTutor.GetQuotaAsync(currentUser.GetCurrentStudentId(), ct));

    [HttpGet("lesson/{maBaiHoc:int}")]
    public async Task<IActionResult> GetLessonContext(int maBaiHoc, CancellationToken ct) =>
        FromResult(await aiTutor.GetLessonContextAsync(currentUser.GetCurrentStudentId(), maBaiHoc, ct));

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskAiTutorRequest request, CancellationToken ct)
    {
        try
        {
            return FromResult(await aiTutor.AskAsync(currentUser.GetCurrentStudentId(), request, ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Người gọi (Web BFF / trình duyệt) đã hủy hoặc hết thời gian chờ: service đã hoàn lượt,
            // không còn ai nhận phản hồi → kết thúc gọn thay vì để exception lan ra (và làm debugger dừng).
            return new EmptyResult();
        }
    }
}
