using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DONET_Academy.Web.Areas.Teacher.Controllers;
[Area("Teacher"), Authorize(Roles=Tv1Roles.Teacher)]
public sealed class WalletController(BackendApiClient api):Controller
{
    public async Task<IActionResult> Index()
    {
        var r=await api.GetAsync<TeacherWalletDto>("api/tv5/teacher/wallet");
        if(!r.Success || r.Value==null) return StatusCode((int)r.Status,r.Error);
        ViewBag.Teacher=r.Value.Teacher; ViewBag.BankAccounts=r.Value.BankAccounts; ViewBag.Payouts=r.Value.Payouts; ViewBag.Splits=r.Value.Splits; ViewBag.CommissionRate=r.Value.CommissionRate; ViewBag.DemoEnabled=r.Value.DemoEnabled;
        ViewBag.Revenue=(await api.GetAsync<TeacherRevenueSummaryDto>("api/tv5/teacher/revenue")).Value;
        return View(r.Value.Wallet);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBankAccount(string tenNganHang,string soTaiKhoan,string tenChuTaiKhoan,string? chiNhanh,bool macDinh=true) => Result(await api.PostAsync<WalletOperationResult>("api/tv5/teacher/bank",new BankRequest(tenNganHang,soTaiKhoan,tenChuTaiKhoan,chiNhanh,macDinh)));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultBankAccount(int id) => Result(await api.PutAsync<WalletOperationResult>($"api/tv5/teacher/bank/{id}/default"));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBankAccount(int id) => Result(await api.SendAsync<WalletOperationResult>(HttpMethod.Delete,$"api/tv5/teacher/bank/{id}"));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestPayout(int maTaiKhoanNhanTien,decimal soTien,string? ghiChu) => Result(await api.PostAsync<WalletOperationResult>("api/tv5/teacher/payout",new PayoutRequest(maTaiKhoanNhanTien,soTien,ghiChu)));
    private IActionResult Result<T>(ApiResult<T> r) => r.Success ? Json(r.Value) : Json(new { success=false,message=r.Error });
}
