using System.Diagnostics;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Models;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Controllers;
public sealed class HomeController(IdentityApiClient api) : Controller
{
    public sealed record HomeData(List<MonHoc> Subjects,List<KhoaHocTriThuc> Courses,List<HoSoGiaoVien> Teachers);
    public async Task<IActionResult> Index()
    {
        var result = await api.SendAsync<HomeData>(HttpMethod.Get,"api/public/home",anonymous:true);
        if (!result.Success) ViewData["Error"] = result.Error;
        ViewBag.Subjects = result.Value?.Subjects ?? new List<MonHoc>();
        ViewBag.Courses = result.Value?.Courses ?? new List<KhoaHocTriThuc>();
        ViewBag.Teachers = result.Value?.Teachers ?? new List<HoSoGiaoVien>();
        return View();
    }
    public IActionResult About() => View();
    public IActionResult Privacy() => View();
    public async Task<IActionResult> Pricing()
    {
        var result = await api.SendAsync<List<PremiumDto>>(HttpMethod.Get,"api/premium",anonymous:true);
        if (!result.Success) ViewData["Error"] = result.Error;
        if (User.IsInRole(AppRoles.Student))
        {
            var status = await api.GetAsync<PremiumStatusDto>("api/premium/me");
            ViewBag.Premium = status.Value;
            if (!status.Success || status.Value == null) ViewData["PremiumError"] = "Chưa tải được trạng thái hội viên. Vui lòng tải lại trang.";
        }
        return View(result.Value ?? new List<PremiumDto>());
    }
    [ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId=Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
