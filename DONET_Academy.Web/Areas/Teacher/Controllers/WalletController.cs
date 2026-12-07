using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DONET_Academy.Web.Areas.Teacher.Controllers;
[Area("Teacher"), Authorize(Roles=AppRoles.Teacher)]
public sealed class WalletController(BackendApiClient api):Controller
{
    public async Task<IActionResult> Index(int? thang, int? nam, TrangThaiLenhRut? status)
    {
        if(!ModelState.IsValid || thang is < 1 or > 12 || nam is < 1 or > 9998 || (status.HasValue && !Enum.IsDefined(status.Value))) return BadRequest();
        var r=await api.GetAsync<TeacherWalletDto>("api/finance/teacher/wallet");
        if(!r.Success || r.Value==null) return StatusCode((int)r.Status,r.Error);
        ViewBag.Teacher=r.Value.Teacher; ViewBag.BankAccounts=r.Value.BankAccounts; ViewBag.PendingPayoutTotal=r.Value.Payouts.Where(p=>p.TrangThai==TrangThaiLenhRut.ChoDuyet).Sum(p=>p.SoTien); ViewBag.Payouts=status.HasValue ? r.Value.Payouts.Where(p=>p.TrangThai==status.Value).ToList() : r.Value.Payouts; ViewBag.Status=status; ViewBag.Escrow=r.Value.Escrow; ViewBag.Thang=thang; ViewBag.Nam=nam; ViewBag.Splits=r.Value.Splits; ViewBag.CommissionRate=r.Value.CommissionRate; ViewBag.DemoEnabled=r.Value.DemoEnabled;
        var query = new List<string>();
        if(thang.HasValue) query.Add($"thang={thang.Value}");
        if(nam.HasValue) query.Add($"nam={nam.Value}");
        ViewBag.Revenue=(await api.GetAsync<TeacherRevenueSummaryDto>("api/finance/teacher/revenue" + (query.Count > 0 ? "?" + string.Join("&",query) : ""))).Value;
        return View(r.Value.Wallet);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBankAccount(string tenNganHang,string soTaiKhoan,string tenChuTaiKhoan,string? chiNhanh,bool macDinh=true) => Result(await api.PostAsync<WalletOperationResult>("api/finance/teacher/bank",new BankRequest(tenNganHang,soTaiKhoan,tenChuTaiKhoan,chiNhanh,macDinh)));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultBankAccount(int id) => Result(await api.PutAsync<WalletOperationResult>($"api/finance/teacher/bank/{id}/default"));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBankAccount(int id) => Result(await api.SendAsync<WalletOperationResult>(HttpMethod.Delete,$"api/finance/teacher/bank/{id}"));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestPayout(int maTaiKhoanNhanTien,decimal soTien,string? ghiChu) => Result(await api.PostAsync<WalletOperationResult>("api/finance/teacher/payout",new PayoutRequest(maTaiKhoanNhanTien,soTien,ghiChu)));
    private IActionResult Result<T>(ApiResult<T> r) => r.Success ? Json(r.Value) : Json(new { success=false,message=r.Error });
}
