using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

[Area("Student"), Authorize(Roles = Tv1Roles.Student), LegacyDemoOnly(Tv1Roles.Student)]
public sealed class DashboardController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<object>(
        "Index", null,
        ("Student", typeof(HoSoHocSinh)),
        ("Courses", typeof(List<KhoaHocTriThuc>)),
        ("Missions", typeof(List<TienDoNhiemVu>)),
        ("UpcomingBookings", typeof(List<DatLich>)),
        ("Wallet", typeof(ViTien)));
}
