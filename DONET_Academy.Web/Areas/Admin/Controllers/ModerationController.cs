using System.Globalization;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

public sealed record AdminModerationVm(
    List<CancellationDto> Cancellations,
    CancelPolicyDto ActivePolicy,
    List<ReportDto> Reports,
    string ActiveTab,
    string? CancelStatus,
    string? ReportStatus);

/// <summary>
/// TV4 (Minh) — Trung tâm Admin duyệt Hủy buổi 48h, cấu hình Chính sách hủy & Kiểm duyệt Báo cáo vi phạm (Frontend BFF).
/// </summary>
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class ModerationController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index(string? cancelStatus, string? reportStatus, string tab = "cancellations")
    {
        var cQuery = string.IsNullOrWhiteSpace(cancelStatus) ? "" : $"?status={Uri.EscapeDataString(cancelStatus)}";
        var rQuery = string.IsNullOrWhiteSpace(reportStatus) ? "" : $"?status={Uri.EscapeDataString(reportStatus)}";

        var cancelsTask = api.GetAsync<List<CancellationDto>>($"api/tutoring/cancellations/admin{cQuery}");
        var policyTask = api.GetAsync<CancelPolicyDto>("api/tutoring/cancellations/policy");
        var reportsTask = api.GetAsync<List<ReportDto>>($"api/moderation/reports{rQuery}");
        await Task.WhenAll(cancelsTask, policyTask, reportsTask);

        if (!cancelsTask.Result.Success) ViewData["Error"] = cancelsTask.Result.Error;
        else if (!reportsTask.Result.Success) ViewData["Error"] = reportsTask.Result.Error;

        var policy = policyTask.Result.Success && policyTask.Result.Value != null
            ? policyTask.Result.Value
            : new CancelPolicyDto(0, "Hủy trước 48 giờ hoàn 100%", 48, 1.0, null, DateTime.UtcNow, true);

        var vm = new AdminModerationVm(
            cancelsTask.Result.Success ? (cancelsTask.Result.Value ?? []) : [],
            policy,
            reportsTask.Result.Success ? (reportsTask.Result.Value ?? []) : [],
            string.Equals(tab, "reports", StringComparison.OrdinalIgnoreCase) ? "reports" : "cancellations",
            cancelStatus,
            reportStatus);

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewCancellation(int id, bool approve, string? ghiChu)
    {
        var res = await api.PutAsync<CancellationDto>($"api/tutoring/cancellations/admin/{id}/review", new ReviewCancellationRequest(approve, ghiChu));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = approve ? "Đã phê duyệt yêu cầu hủy và xử lý dòng tiền thành công." : "Đã từ chối yêu cầu hủy buổi học.";
        return RedirectToAction(nameof(Index), new { tab = "cancellations" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePolicy(string tenChinhSach, int soGioTruocBuoiHoc, string tiLeHoanTien, string? moTa)
    {
        var normalized = (tiLeHoanTien ?? "").Trim().Replace(',', '.');
        if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedRate) ||
            parsedRate < 0.0 || parsedRate > 1.0)
        {
            TempData["Error"] = "Tỷ lệ hoàn tiền phải nằm trong khoảng từ 0.0 đến 1.0 (ví dụ: 1.0 hoặc 0.85).";
            return RedirectToAction(nameof(Index), new { tab = "cancellations" });
        }

        var res = await api.PutAsync<CancelPolicyDto>(
            "api/tutoring/cancellations/admin/policy",
            new UpdateCancelPolicyRequest(tenChinhSach, soGioTruocBuoiHoc, parsedRate, moTa));

        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã cập nhật phiên bản Chính sách hủy buổi học mới.";
        return RedirectToAction(nameof(Index), new { tab = "cancellations" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveReport(int id, bool hideContent, string? ghiChuXuLy)
    {
        var res = await api.PutAsync<ReportDto>($"api/moderation/reports/{id}/resolve", new ResolveReportRequest(hideContent, ghiChuXuLy));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = hideContent ? "Đã ẩn nội dung vi phạm và hoàn tất báo cáo." : "Đã bỏ qua báo cáo vi phạm.";
        return RedirectToAction(nameof(Index), new { tab = "reports" });
    }
}
