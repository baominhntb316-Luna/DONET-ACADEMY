using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

// TV3 — Phòng luyện thi & Khảo thí (bỏ [LegacyDemoOnly] khi nối API thật TV3)
[Area("Student"), Authorize(Roles = Tv1Roles.Student), LegacyDemoOnly(Tv1Roles.Student)]
public sealed class ExamsController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<BoDe>>("Index", null);
    public Task<IActionResult> Take(int id) => DemoAsync<BoDe>("Take", $"?id={id}");
    public Task<IActionResult> Result(int id) => DemoAsync<BoDe>("Result", $"?id={id}");
    [HttpPost, ValidateAntiForgeryToken] public IActionResult Submit(int examId) => RedirectToAction("Result", new { id = examId });
}
