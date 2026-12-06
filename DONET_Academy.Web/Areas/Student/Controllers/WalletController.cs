using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DONET_Academy.Web.Areas.Student.Controllers;
[Area("Student"), Authorize(Roles=Tv1Roles.Student)]
public sealed class WalletController(BackendApiClient api):Controller
{
    public async Task<IActionResult> Index()
    {
        var r=await api.GetAsync<StudentWalletDto>("api/tv5/student/wallet");
        if(!r.Success || r.Value==null) return StatusCode((int)r.Status,r.Error);
        ViewBag.Escrow=r.Value.Escrow; ViewBag.DemoEnabled=r.Value.DemoEnabled;
        return View(r.Value.Wallet);
    }
    public async Task<IActionResult> Transaction(int id)
    {
        var r=await api.GetAsync<LedgerDetailDto>($"api/tv5/transactions/{id}");
        if(!r.Success || r.Value==null) return StatusCode((int)r.Status,r.Error);
        return View("~/Views/Shared/FinanceTransaction.cshtml",r.Value);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> InitTopup(decimal amount) => Result(await api.PostAsync<TopupInitResult>("api/tv5/student/topup",new TopupRequest(amount)));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateWebhook(string maGiaoDichCong,decimal amount) => Result(await api.PostAsync<WalletOperationResult>("api/tv5/student/demo-confirm",new DemoTopupRequest(maGiaoDichCong,amount)));
    private IActionResult Result<T>(ApiResult<T> r) => r.Success ? Json(r.Value) : Json(new { success=false,message=r.Error });
}
