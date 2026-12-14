using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DONET_Academy.Web.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles=Tv1Roles.Admin)]
public sealed class PayoutsController(BackendApiClient api, IWebHostEnvironment env, IConfiguration config):Controller
{
    public async Task<IActionResult> Index(TrangThaiLenhRut? status)
    {
        if(!ModelState.IsValid || (status.HasValue && !Enum.IsDefined(status.Value))) return BadRequest();
        ViewBag.Status=status;
        // Khớp Backend: Production chỉ bật khi đặt Tv5:EnableSandboxPayment=true (cả trên service web).
        ViewBag.DemoEnabled = (env.IsDevelopment() && (config.GetValue<bool?>("Demo:EnableMockPayment") ?? config.GetValue<bool?>("Tv1:SeedDemo") ?? true))
            || config.GetValue<bool>("Tv5:EnableSandboxPayment");
        var r=await api.GetAsync<List<LenhRutTien>>(status.HasValue ? $"api/tv5/admin/payouts?status={(int)status.Value}" : "api/tv5/admin/payouts");
        if(!r.Success) ViewData["Error"]=r.Error;
        return View(r.Value??new());
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id,string? note) => Result(await api.PostAsync<WalletOperationResult>($"api/tv5/admin/payouts/{id}/review",new PayoutReviewRequest(true,note)));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id,string? reason) => Result(await api.PostAsync<WalletOperationResult>($"api/tv5/admin/payouts/{id}/review",new PayoutReviewRequest(false,reason)));
    private IActionResult Result<T>(ApiResult<T> r) => r.Success ? Json(r.Value) : Json(new { success=false,message=r.Error });
}
