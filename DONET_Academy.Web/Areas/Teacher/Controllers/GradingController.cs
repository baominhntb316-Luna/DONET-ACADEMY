using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Teacher.Controllers;

[Area("Teacher"), Authorize(Roles = AppRoles.Teacher)]
public sealed class GradingController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/ExaminationApp.cshtml", "grading");
}
