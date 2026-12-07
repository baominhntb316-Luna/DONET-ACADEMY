using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

[Area("Student"), Authorize(Roles = AppRoles.Student)]
public sealed class DashboardController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var res = await api.GetAsync<StudentDashboardDto>("api/dashboard/student");
        if (!res.Success || res.Value == null)
        {
            ViewData["Error"] = res.Error;
            return View(new StudentDashboardDto(
                User.Identity?.Name ?? "Học sinh DONET",
                "THPT",
                0,
                "Tân Binh",
                false,
                null,
                0m,
                0m,
                0,
                20,
                [],
                [],
                []));
        }

        return View(res.Value);
    }
}
