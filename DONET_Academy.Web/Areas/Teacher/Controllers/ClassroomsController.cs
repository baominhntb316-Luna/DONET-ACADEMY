using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

// TV4 (Minh) — Phòng học trực tuyến 1-1 & Nghiệm thu buổi dạy (bỏ [LegacyDemoOnly] khi nối API thật TV4)
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher), LegacyDemoOnly(Tv1Roles.Teacher)]
public sealed class ClassroomsController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<PhienHoc1V1>>("Index", null);
}
