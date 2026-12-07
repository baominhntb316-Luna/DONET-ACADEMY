using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>TV2 — Trợ lý AI Tutor & quota ngày (Frontend BFF).</summary>
[Area("Student"), Authorize(Roles = Tv1Roles.Student)]
public sealed class AiTutorController(BackendApiClient api) : Controller
{
    /// <param name="baiHoc">Mở từ nút "Hỏi AI về bài này" ở trang học: AI trả lời theo ngữ cảnh bài.</param>
    public async Task<IActionResult> Index(int? baiHoc)
    {
        var quotaTask = api.GetAsync<AiQuotaDto>("api/academic/ai-tutor/quota");
        var optionsTask = api.GetAsync<RegistrationOptionsDto>("api/profiles/options", anonymous: true);
        var lessonTask = baiHoc is > 0
            ? api.GetAsync<AiLessonContextDto>($"api/academic/ai-tutor/lesson/{baiHoc.Value}")
            : Task.FromResult<ApiResult<AiLessonContextDto>>(null!);
        await Task.WhenAll(quotaTask, optionsTask, lessonTask);

        if (!quotaTask.Result.Success) ViewData["Error"] = quotaTask.Result.Error;
        if (lessonTask.Result is { } lr)
        {
            if (lr.Success) ViewBag.Lesson = lr.Value;
            else ViewData["Error"] ??= lr.Error;
        }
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
