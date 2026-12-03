using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

// TV5 — Ví giảng viên, Tài khoản ngân hàng & Lệnh rút tiền (bỏ [LegacyDemoOnly] khi nối API thật TV5)
[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher), LegacyDemoOnly(Tv1Roles.Teacher)]
public sealed class WalletController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<ViTien>(
        "Index", null,
        ("Teacher", typeof(HoSoGiaoVien)),
        ("Payouts", typeof(List<LenhRutTien>)),
        ("Splits", typeof(List<PhanChiaDoanhThu>)));
}
