using System.Web;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>
/// TV4 (Minh) — Tìm Gia sư 1-1, Đặt lịch + Escrow, Phiên học, Hủy 48h & Đánh giá (Frontend BFF).
/// </summary>
[Area("Student"), Authorize(Roles = Tv1Roles.Student)]
public sealed class TutorsController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index(int? maMonHoc, string? search, decimal? maxPrice, string? tab)
    {
        var qs = HttpUtility.ParseQueryString(string.Empty);
        if (maMonHoc.HasValue) qs["maMonHoc"] = maMonHoc.Value.ToString();
        if (!string.IsNullOrWhiteSpace(search)) qs["search"] = search.Trim();
        if (maxPrice.HasValue) qs["maxPrice"] = maxPrice.Value.ToString();
        var query = qs.Count > 0 ? "?" + qs : string.Empty;

        var tutorsTask = api.GetAsync<List<TutorListItemDto>>($"api/tutoring/tutors{query}");
        var bookingsTask = api.GetAsync<List<BookingDto>>("api/tutoring/bookings/my");
        var optionsTask = api.GetAsync<RegistrationOptionsDto>("api/auth/registration-options", anonymous: true);
        await Task.WhenAll(tutorsTask, bookingsTask, optionsTask);

        var tutorsRes = tutorsTask.Result;
        var bookingsRes = bookingsTask.Result;
        if (!tutorsRes.Success)
            ViewData["Error"] = tutorsRes.Error;
        else if (!bookingsRes.Success)
            ViewData["Error"] = bookingsRes.Error;

        ViewBag.MyBookings = bookingsRes.Success ? (bookingsRes.Value ?? []) : new List<BookingDto>();
        ViewBag.Subjects = optionsTask.Result.Success ? (optionsTask.Result.Value?.Subjects ?? []) : new List<LookupDto>();
        ViewBag.FilterMonHoc = maMonHoc;
        ViewBag.FilterSearch = search;
        ViewBag.FilterMaxPrice = maxPrice;
        ViewBag.ActiveTab = string.Equals(tab, "bookings", StringComparison.OrdinalIgnoreCase) ? "bookings" : "tutors";

        return View(tutorsRes.Success ? (tutorsRes.Value ?? []) : new List<TutorListItemDto>());
    }

    public async Task<IActionResult> Book(int id)
    {
        var res = await api.GetAsync<BookingConfirmDto>($"api/tutoring/bookings/slot/{id}");
        if (!res.Success || res.Value == null)
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Index));
        }
        return View(res.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmBook(int maLichRanh, string? rowVersionBase64)
    {
        var res = await api.PostAsync<BookingDto>("api/tutoring/bookings", new CreateBookingRequest(maLichRanh, rowVersionBase64));
        if (!res.Success)
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Book), new { id = maLichRanh });
        }

        TempData["Success"] = $"Đặt lịch 1-1 thành công! Mã phòng học: {res.Value?.MaPhong}. Học phí đang được tạm giữ an toàn.";
        return RedirectToAction(nameof(Index), new { tab = "bookings" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestCancel(int maDatLich, string lyDoHuy)
    {
        var res = await api.PostAsync<CancellationDto>("api/tutoring/cancellations", new CreateCancellationRequest(maDatLich, lyDoHuy));
        if (!res.Success)
            TempData["Error"] = res.Error;
        else
            TempData["Success"] = res.Value?.DungHan == true
                ? $"Đã gửi yêu cầu hủy đúng hạn (>= 48h, dự kiến hoàn {res.Value.SoTienDuocHoan:N0}đ) chờ Admin phê duyệt."
                : "Đã gửi yêu cầu hủy sát giờ (< 48h, hoàn 0đ theo chính sách) chờ Admin phê duyệt.";

        return RedirectToAction(nameof(Index), new { tab = "bookings" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReview(int maDatLich, int soSao, string? binhLuan)
    {
        var res = await api.PostAsync<ReviewDto>("api/tutoring/reviews", new CreateReviewRequest(maDatLich, soSao, binhLuan));
        if (!res.Success)
            TempData["Error"] = res.Error;
        else
            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá chất lượng buổi học!";

        return RedirectToAction(nameof(Index), new { tab = "bookings" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> JoinSession(int maPhienHoc)
    {
        var res = await api.PostAsync<SessionDto>($"api/tutoring/sessions/{maPhienHoc}/join");
        if (!res.Success)
            TempData["Error"] = res.Error;
        else
            TempData["Success"] = $"Đã điểm danh vào phòng {res.Value?.MaPhong}. Đường dẫn phòng học: {res.Value?.LinkPhongHoc}";

        return RedirectToAction(nameof(Index), new { tab = "bookings" });
    }
}
