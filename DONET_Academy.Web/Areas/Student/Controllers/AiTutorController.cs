using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>TV2 — Trợ lý AI Tutor & quota ngày (Frontend BFF).</summary>
[Area("Student"), Authorize(Roles = Tv1Roles.Student)]
public sealed class AiTutorController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var quotaTask = api.GetAsync<AiQuotaDto>("api/academic/ai-tutor/quota");
        var optionsTask = api.GetAsync<RegistrationOptionsDto>("api/profiles/options", anonymous: true);
        await Task.WhenAll(quotaTask, optionsTask);

        if (!quotaTask.Result.Success) ViewData["Error"] = quotaTask.Result.Error;
        ViewBag.Subjects = optionsTask.Result.Success ? (optionsTask.Result.Value?.Subjects ?? []) : new List<LookupDto>();
        return View(quotaTask.Result.Value);
    }

    /// <summary>AJAX (tv2-ai-tutor.js): gửi câu hỏi, trả JSON câu trả lời + quota mới.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask([FromBody] AskAiTutorRequest? request)
    {
        // Kiểm tra ngay tại BFF để học sinh nhận thông báo tiếng Việt thay vì lỗi chung của API.
        if (request == null || !ModelState.IsValid)
            return BadRequest(new { error = ModelState.FirstErrorOr("Câu hỏi không hợp lệ.") });

        var res = await api.PostAsync<AiTutorAnswerDto>("api/academic/ai-tutor/ask", request);
        if (!res.Success)
            return StatusCode((int)res.Status, new { error = res.Error });
        return Ok(res.Value);
    }
}
