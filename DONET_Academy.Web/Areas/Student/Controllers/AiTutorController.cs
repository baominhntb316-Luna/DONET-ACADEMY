using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

// TV2 — Trợ lý AI Tutor & Quota ngày (bỏ [LegacyDemoOnly] khi nối API thật TV2)
[Area("Student"), Authorize(Roles = Tv1Roles.Student), LegacyDemoOnly(Tv1Roles.Student)]
public sealed class AiTutorController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<QuotaAI>("Index", null);
}
