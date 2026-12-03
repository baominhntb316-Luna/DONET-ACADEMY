using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

// TV5 — Bảng điều khiển Giáo viên & Tổng quan doanh thu (bỏ [LegacyDemoOnly] khi nối API thật)
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher), LegacyDemoOnly(Tv1Roles.Teacher)]
public sealed class DashboardController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<object>(
        "Index", null,
        ("Teacher", typeof(HoSoGiaoVien)),
        ("Slots", typeof(List<LichRanhGiaoVien>)),
        ("Wallet", typeof(ViTien)));
}
