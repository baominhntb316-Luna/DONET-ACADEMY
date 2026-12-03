using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace DONET_Academy.Web.Areas.Student.Controllers;
[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class CoursesController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index(int? monHocId) => DemoAsync<List<KhoaHocTriThuc>>("Index", monHocId.HasValue ? $"?monHocId={monHocId.Value}" : null, ("Subjects",typeof(List<MonHoc>)), ("SelectedSubjectId",typeof(int)));
    public Task<IActionResult> Details(int id) => DemoAsync<KhoaHocTriThuc>("Details", $"?id={id}");
    public Task<IActionResult> Learn(int id) => DemoAsync<BaiHoc>("Learn", $"?id={id}");
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class ExamsController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/Tv3.cshtml", "exams");
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class TutorsController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<HoSoGiaoVien>>("Index", null);
    public Task<IActionResult> Book(int id) => DemoAsync<LichRanhGiaoVien>("Book", $"?id={id}");
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class AssignmentsController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/Tv3.cshtml", "assignments");
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class WalletController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<ViTien>("Index", null, ("Escrow",typeof(List<KhoanTamGiu>)));
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class MissionsController : Controller
{
    public IActionResult Index() => View("~/Views/Shared/Tv3.cshtml", "missions");
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class AiTutorController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<QuotaAI>("Index", null);
}

[Area("Student"), Authorize(Roles="HocSinh")]
public sealed class CommunityController(Tv1ApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<BaiDang>>("Index", null);
}
