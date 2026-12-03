using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

// TV5 — Quản trị Duyệt lệnh rút tiền giáo viên (bỏ [LegacyDemoOnly] khi nối API thật TV5)
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin), LegacyDemoOnly(Tv1Roles.Admin)]
public sealed class PayoutsController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<LenhRutTien>>("Index", null);
}
