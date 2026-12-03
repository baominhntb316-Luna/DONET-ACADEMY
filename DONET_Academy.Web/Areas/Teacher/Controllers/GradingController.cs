using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

// TV3 — Chấm bài tập học sinh đã nộp (bỏ [LegacyDemoOnly] khi nối API thật TV3)
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher), LegacyDemoOnly(Tv1Roles.Teacher)]
public sealed class GradingController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<BaiTapGiao>>("Index", null);
}
