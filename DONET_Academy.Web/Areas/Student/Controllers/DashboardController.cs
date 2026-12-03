using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DONET_Academy.Web.Areas.Student.Controllers;

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class DashboardController(BackendApiClient api) : LegacyDemoController(api)
{
    public async Task<IActionResult> Index()
    {
        var learning = await Api.SendAsync<JsonElement>(HttpMethod.Get, "api/tv3/me/missions");
        if (!learning.Success) return StatusCode((int)learning.Status, learning.Error);
        ViewBag.Learning = learning.Value;
        var demo = await DemoAsync<object>("Index", null, ("Student", typeof(HoSoHocSinh)),
            ("Courses", typeof(List<KhoaHocTriThuc>)), ("UpcomingBookings", typeof(List<DatLich>)), ("Wallet", typeof(ViTien)));
        if (demo is ViewResult) return demo;
        return View("~/Views/Shared/Tv3.cshtml", "missions");
    }
}
