using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DONET_Academy.Web.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles="Admin")]
public sealed class AcademicsController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/ExaminationApp.cshtml","admin");
}
