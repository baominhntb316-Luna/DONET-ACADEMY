using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

// TV2 — Khóa học tri thức (bỏ [LegacyDemoOnly] khi nối API thật TV2)
[Area("Student"), Authorize(Roles = Tv1Roles.Student), LegacyDemoOnly(Tv1Roles.Student)]
public sealed class CoursesController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index(int? monHocId) => DemoAsync<List<KhoaHocTriThuc>>(
        "Index",
        monHocId.HasValue ? $"?monHocId={monHocId.Value}" : null,
        ("Subjects", typeof(List<MonHoc>)),
        ("SelectedSubjectId", typeof(int)));

    public Task<IActionResult> Details(int id) => DemoAsync<KhoaHocTriThuc>("Details", $"?id={id}");
    public Task<IActionResult> Learn(int id) => DemoAsync<BaiHoc>("Learn", $"?id={id}");
}
