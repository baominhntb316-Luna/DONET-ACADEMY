using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

[Area("Student"), Authorize(Roles = AppRoles.Student)]
public sealed class AssignmentsController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/ExaminationApp.cshtml", "assignments");
}
