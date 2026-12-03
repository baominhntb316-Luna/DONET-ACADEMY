using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

// TV4 (Minh) — Quản lý Lịch rảnh dạy 1-1 (bỏ [LegacyDemoOnly] khi nối API thật TV4)
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher), LegacyDemoOnly(Tv1Roles.Teacher)]
public sealed class ScheduleController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<LichRanhGiaoVien>>("Index", null, ("Subjects", typeof(List<MonHoc>)));
}
