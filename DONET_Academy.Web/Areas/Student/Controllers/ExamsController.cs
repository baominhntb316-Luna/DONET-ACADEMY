using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

[Area("Student"), Authorize(Roles = Tv1Roles.Student)]
public sealed class ExamsController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/Tv3.cshtml", "exams");
}
