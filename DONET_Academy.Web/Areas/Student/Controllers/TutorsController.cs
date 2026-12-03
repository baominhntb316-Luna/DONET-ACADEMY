using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

// TV4 (Minh) — Tìm Gia sư 1-1, Đặt lịch, Hủy 48h & Đánh giá (bỏ [LegacyDemoOnly] khi nối API thật TV4)
[Area("Student"), Authorize(Roles = Tv1Roles.Student), LegacyDemoOnly(Tv1Roles.Student)]
public sealed class TutorsController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<HoSoGiaoVien>>("Index", null);
    public Task<IActionResult> Book(int id) => DemoAsync<LichRanhGiaoVien>("Book", $"?id={id}");
}
