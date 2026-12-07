using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
namespace DONET_Academy.Web.Areas.Student.Controllers;
[Area("Student"), Authorize(Roles=AppRoles.Student)]
public sealed class WalletController(BackendApiClient api):Controller
{
    public async Task<IActionResult> Index()
    {
        var r=await api.GetAsync<StudentWalletDto>("api/finance/student/wallet");
        if(!r.Success || r.Value==null) return StatusCode((int)r.Status,r.Error);
        ViewBag.Escrow=r.Value.Escrow; ViewBag.DemoEnabled=r.Value.DemoEnabled;
        return View(r.Value.Wallet);
    }
    public async Task<IActionResult> Transaction(int id)
    {
        var r=await api.GetAsync<LedgerDetailDto>($"api/finance/transactions/{id}");
        if(!r.Success || r.Value==null) return StatusCode((int)r.Status,r.Error);
        return View("~/Views/Shared/FinanceTransaction.cshtml",r.Value);
    }
    [HttpGet]
    public async Task<IActionResult> TopupQr(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 100) return BadRequest();
        var r = await api.GetAsync<StudentWalletDto>("api/finance/student/wallet");
        if (!r.Success || r.Value == null) return StatusCode((int)r.Status, r.Error);
        var payment = r.Value.Wallet?.GiaoDichThanhToans.FirstOrDefault(p => p.MaGiaoDichNgoai == code && p.PhuongThuc == "VietQR-Demo" && p.TrangThai == DONET_Academy.Core.Enums.TrangThaiGiaoDich.DangXuLy);
        if (payment == null) return NotFound();
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode($"DONET DEMO | {payment.MaGiaoDichNgoai} | {payment.SoTien:0} VND | DONET NAP {payment.MaGiaoDichNgoai}", QRCodeGenerator.ECCLevel.Q);
        using var qr = new PngByteQRCode(data);
        Response.Headers.CacheControl = "no-store";
        return File(qr.GetGraphic(8), "image/png");
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> InitTopup(decimal amount) => Result(await api.PostAsync<TopupInitResult>("api/finance/student/topup",new TopupRequest(amount)));
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateWebhook(string maGiaoDichCong,decimal amount) => Result(await api.PostAsync<WalletOperationResult>("api/finance/student/demo-confirm",new DemoTopupRequest(maGiaoDichCong,amount)));
    private IActionResult Result<T>(ApiResult<T> r) => r.Success ? Json(r.Value) : Json(new { success=false,message=r.Error });
}
