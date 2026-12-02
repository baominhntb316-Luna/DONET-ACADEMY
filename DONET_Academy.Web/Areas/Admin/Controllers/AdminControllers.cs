using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace DONET_Academy.Web.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles="Admin")]
public sealed class PayoutsController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<LenhRutTien>>("Index", null);
}
