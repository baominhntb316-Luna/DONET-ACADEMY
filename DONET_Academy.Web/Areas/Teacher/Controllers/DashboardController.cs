using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

[Area("Teacher"), Authorize(Roles = Tv1Roles.Teacher)]
public sealed class DashboardController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var res = await api.GetAsync<TeacherDashboardDto>("api/dashboard/teacher");
        if (!res.Success || res.Value == null)
        {
            ViewData["Error"] = res.Error;
            return View(new TeacherDashboardDto(
                User.Identity?.Name ?? "Giáo viên DONET",
                null,
                null,
                0,
                0,
                "ChoDuyet",
                0m,
                0m,
                0,
                0.20,
                0,
                [],
                []));
        }

        return View(res.Value);
    }
}
