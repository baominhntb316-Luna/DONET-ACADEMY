using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace DONET_Academy.Web.Areas.Student.Controllers;
[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class DashboardController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<object>("Index", null, ("Student",typeof(HoSoHocSinh)), ("Courses",typeof(List<KhoaHocTriThuc>)), ("Missions",typeof(List<TienDoNhiemVu>)), ("UpcomingBookings",typeof(List<DatLich>)), ("Wallet",typeof(ViTien)));
}
