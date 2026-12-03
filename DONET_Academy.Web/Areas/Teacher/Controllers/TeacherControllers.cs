using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace DONET_Academy.Web.Areas.Teacher.Controllers;
[Area("Teacher"), Authorize(Roles="GiaoVien")]
public sealed class DashboardController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<object>("Index", null, ("Teacher",typeof(HoSoGiaoVien)), ("Slots",typeof(List<LichRanhGiaoVien>)), ("Wallet",typeof(ViTien)));
}

[Area("Teacher"), Authorize(Roles="GiaoVien")]
public sealed class ScheduleController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<LichRanhGiaoVien>>("Index", null, ("Subjects",typeof(List<MonHoc>)));
}

[Area("Teacher"), Authorize(Roles="GiaoVien")]
public sealed class ClassroomsController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<PhienHoc1V1>>("Index", null);
}

[Area("Teacher"), Authorize(Roles="GiaoVien")]
public sealed class ExamBankController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<BoDe>>("Index", null, ("Questions",typeof(List<CauHoi>)));
}

[Area("Teacher"), Authorize(Roles="GiaoVien")]
public sealed class GradingController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<BaiTapGiao>>("Index", null);
}

[Area("Teacher"), Authorize(Roles="GiaoVien")]
public sealed class WalletController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<ViTien>("Index", null, ("Teacher",typeof(HoSoGiaoVien)), ("Payouts",typeof(List<LenhRutTien>)), ("Splits",typeof(List<PhanChiaDoanhThu>)));
}
