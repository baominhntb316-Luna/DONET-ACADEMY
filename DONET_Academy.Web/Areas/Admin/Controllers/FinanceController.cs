using System.Globalization;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class FinanceController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        var result = await api.GetAsync<List<WalletSummaryDto>>("api/finance/admin/wallets");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new());
    }

    public async Task<IActionResult> Wallet(int id)
    {
        var result = await api.GetAsync<WalletLedgerDto>($"api/finance/admin/wallets/{id}");
        if (!result.Success || result.Value == null) { TempData["Error"] = result.Error; return RedirectToAction(nameof(Index)); }
        return View(result.Value);
    }

    public async Task<IActionResult> Transaction(int id)
    {
        var result = await api.GetAsync<LedgerDetailDto>($"api/finance/transactions/{id}");
        if (!result.Success || result.Value == null) { TempData["Error"] = result.Error; return RedirectToAction(nameof(Index)); }
        return View("~/Views/Shared/FinanceTransaction.cshtml", result.Value);
    }

    public async Task<IActionResult> Payments(decimal? amount, TrangThaiGiaoDich? status)
    {
        if (amount < 0) ModelState.AddModelError(nameof(amount), "Số tiền không được âm.");
        if (status.HasValue && !Enum.IsDefined(status.Value)) ModelState.AddModelError(nameof(status), "Trạng thái không hợp lệ.");
        if (!ModelState.IsValid) return View(new List<PaymentDetailDto>());
        var query = new List<string>();
        if (amount.HasValue) query.Add("amount=" + amount.Value.ToString(CultureInfo.InvariantCulture));
        if (status.HasValue) query.Add("status=" + (int)status.Value);
        var result = await api.GetAsync<List<PaymentDetailDto>>("api/finance/admin/payments" + (query.Count > 0 ? "?" + string.Join("&", query) : ""));
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new());
    }

    public async Task<IActionResult> Commission()
    {
        var result = await api.GetAsync<List<ChinhSachHoaHong>>("api/finance/admin/commission");
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value ?? new());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCommission(CommissionPolicyRequest request)
    {
        if (request.TeacherPercent + request.PlatformPercent != 100) ModelState.AddModelError("", "Tổng tỷ lệ giáo viên và nền tảng phải bằng 100%.");
        if (request.Start == default) ModelState.AddModelError("", "Vui lòng chọn ngày bắt đầu.");
        if (request.End.HasValue && request.End <= request.Start) ModelState.AddModelError("", "Ngày kết thúc phải sau ngày bắt đầu.");
        if (ModelState.IsValid)
        {
            var result = await api.PostAsync<object>("api/finance/admin/commission", request);
            if (result.Success) { TempData["Success"] = "Đã thêm chính sách hoa hồng."; return RedirectToAction(nameof(Commission)); }
            ModelState.AddModelError("", result.Error);
        }
        var policies = await api.GetAsync<List<ChinhSachHoaHong>>("api/finance/admin/commission");
        if (!policies.Success) ViewData["Error"] = policies.Error;
        return View("Commission", policies.Value ?? new());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCommission(int id)
    {
        var result = await api.PostAsync<object>($"api/finance/admin/commission/{id}/toggle");
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Đã cập nhật trạng thái chính sách hoa hồng."
            : result.Error;
        return RedirectToAction(nameof(Commission));
    }

    public async Task<IActionResult> Revenue(int? thang, int? nam)
    {
        if (thang.HasValue && (thang < 1 || thang > 12)) ModelState.AddModelError(nameof(thang), "Tháng phải từ 1 đến 12.");
        if (nam.HasValue && (nam < 1 || nam > 9998)) ModelState.AddModelError(nameof(nam), "Năm phải từ 1 đến 9998.");
        if (!ModelState.IsValid) return View((AdminRevenueSummaryDto?)null);
        var query = new List<string>();
        if (thang.HasValue) query.Add("thang=" + thang.Value);
        if (nam.HasValue) query.Add("nam=" + nam.Value);
        var result = await api.GetAsync<AdminRevenueSummaryDto>("api/finance/admin/revenue" + (query.Count > 0 ? "?" + string.Join("&", query) : ""));
        if (!result.Success) ViewData["Error"] = result.Error;
        return View(result.Value);
    }
}
