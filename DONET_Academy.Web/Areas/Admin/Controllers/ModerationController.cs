using System.Globalization;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

public sealed record AdminModerationVm(
    List<CancellationDto> Cancellations,
    CancelPolicyDto ActivePolicy,
    List<CancelPolicyDto> PolicyHistory,
    List<ReportDto> Reports,
    string ActiveTab,
    string? CancelStatus,
    string? ReportStatus);

/// <summary>
/// TV4 (Minh) — Trung tâm Admin duyệt Hủy buổi, cấu hình Chính sách hủy &amp; Kiểm duyệt Báo cáo vi phạm (Frontend BFF).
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
        var policyHistoryTask = api.GetAsync<List<CancelPolicyDto>>("api/tutoring/cancellations/admin/policies");
        var reportsTask = api.GetAsync<List<ReportDto>>($"api/moderation/reports{rQuery}");
        await Task.WhenAll(cancelsTask, policyTask, policyHistoryTask, reportsTask);

        if (!cancelsTask.Result.Success) ViewData["Error"] = cancelsTask.Result.Error;
        else if (!reportsTask.Result.Success) ViewData["Error"] = reportsTask.Result.Error;
        else if (!policyHistoryTask.Result.Success) ViewData["Error"] = policyHistoryTask.Result.Error;

        var policy = policyTask.Result.Success && policyTask.Result.Value != null
            ? policyTask.Result.Value
            : new CancelPolicyDto(0, "Chính sách hủy buổi học mặc định", 48, 1.0, null, DateTime.UtcNow, true);

        var policyHistory = policyHistoryTask.Result.Success && policyHistoryTask.Result.Value != null
            ? policyHistoryTask.Result.Value
            : [];

        ViewBag.PolicyHistory = policyHistory;

        var vm = new AdminModerationVm(
            cancelsTask.Result.Success ? (cancelsTask.Result.Value ?? []) : [],
            policy,
            policyHistory,
            reportsTask.Result.Success ? (reportsTask.Result.Value ?? []) : [],
            string.Equals(tab, "reports", StringComparison.OrdinalIgnoreCase) ? "reports" : "cancellations",
            cancelStatus,
            reportStatus);

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewCancellation(
        int id,
        bool approve,
        string? ghiChu,
        string? cancelStatus,
        string? reportStatus)
    {
        var res = await api.PutAsync<CancellationDto>($"api/tutoring/cancellations/admin/{id}/review", new ReviewCancellationRequest(approve, ghiChu));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = approve ? "Đã phê duyệt yêu cầu hủy và xử lý dòng tiền thành công." : "Đã từ chối yêu cầu hủy buổi học.";
        return RedirectToAction(nameof(Index), new { tab = "cancellations", cancelStatus, reportStatus });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePolicy(
        string tenChinhSach,
        int soGioTruocBuoiHoc,
        string tiLeHoanTien,
        string? moTa,
        bool isPercent = false,
        string? cancelStatus = null,
        string? reportStatus = null)
    {
        if (soGioTruocBuoiHoc is < 1 or > 720)
        {
            TempData["Error"] = "Số giờ báo trước tối thiểu phải nằm trong khoảng từ 1 đến 720 giờ.";
            return RedirectToAction(nameof(Index), new { tab = "cancellations", cancelStatus, reportStatus });
        }

        var normalized = (tiLeHoanTien ?? "").Trim().Replace("%", "", StringComparison.Ordinal).Replace(',', '.');
        if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedRate) ||
            double.IsNaN(parsedRate) ||
            double.IsInfinity(parsedRate))
        {
            TempData["Error"] = "Tỷ lệ hoàn tiền không hợp lệ.";
            return RedirectToAction(nameof(Index), new { tab = "cancellations", cancelStatus, reportStatus });
        }

        var rate = isPercent
            ? Math.Round(parsedRate / 100.0, 4)
            : (parsedRate > 1.0 ? Math.Round(parsedRate / 100.0, 4) : parsedRate);

        if (rate < 0.0 || rate > 1.0)
        {
            TempData["Error"] = "Tỷ lệ hoàn tiền phải nằm trong khoảng từ 0% đến 100%.";
            return RedirectToAction(nameof(Index), new { tab = "cancellations", cancelStatus, reportStatus });
        }

        var res = await api.PutAsync<CancelPolicyDto>(
            "api/tutoring/cancellations/admin/policy",
            new UpdateCancelPolicyRequest(tenChinhSach, soGioTruocBuoiHoc, rate, moTa));

        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã cập nhật phiên bản Chính sách hủy buổi học mới.";
        return RedirectToAction(nameof(Index), new { tab = "cancellations", cancelStatus, reportStatus });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveReport(
        int id,
        bool hideContent,
        string? ghiChuXuLy,
        string? loaiDoiTuong = null,
        string? cancelStatus = null,
        string? reportStatus = null)
    {
        var res = await api.PutAsync<ReportDto>($"api/moderation/reports/{id}/resolve", new ResolveReportRequest(hideContent, ghiChuXuLy));
        if (!res.Success) TempData["Error"] = res.Error;
        else if (hideContent && string.Equals(loaiDoiTuong, "NguoiDung", StringComparison.OrdinalIgnoreCase))
            TempData["Success"] = "Đã khóa tài khoản vi phạm và hoàn tiền các lịch học liên quan (nếu có).";
        else
            TempData["Success"] = hideContent ? "Đã ẩn nội dung vi phạm và hoàn tất báo cáo." : "Đã bỏ qua báo cáo vi phạm.";
        return RedirectToAction(nameof(Index), new { tab = "reports", cancelStatus, reportStatus });
    }
}
