using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

// TV4 (Minh) — Diễn đàn Cộng đồng, Bình luận, Vote & Báo cáo vi phạm (bỏ [LegacyDemoOnly] khi nối API thật TV4)
[Area("Student"), Authorize(Roles = Tv1Roles.Student), LegacyDemoOnly(Tv1Roles.Student)]
public sealed class CommunityController(BackendApiClient api) : LegacyDemoController(api)
{
    public Task<IActionResult> Index() => DemoAsync<List<BaiDang>>("Index", null);
}
