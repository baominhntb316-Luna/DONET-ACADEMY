using System.Globalization;
using System.Web;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>
/// TV4 (Minh) — Tìm Gia sư 1-1, Đặt lịch + Escrow, Phiên học, Hủy 48h & Đánh giá (Frontend BFF).
/// </summary>
[Area("Student"), Authorize(Roles = AppRoles.Student)]
public sealed class TutorsController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index(int? maMonHoc, string? search, decimal? maxPrice, string? tab, int? subjectId = null)
    {
        maMonHoc ??= subjectId;
        var qs = HttpUtility.ParseQueryString(string.Empty);
        if (maMonHoc.HasValue) qs["maMonHoc"] = maMonHoc.Value.ToString();
        if (!string.IsNullOrWhiteSpace(search)) qs["search"] = search.Trim();
        if (maxPrice.HasValue) qs["maxPrice"] = maxPrice.Value.ToString(CultureInfo.InvariantCulture);
        var query = qs.Count > 0 ? "?" + qs : string.Empty;

        var tutorsTask = api.GetAsync<List<TutorListItemDto>>($"api/tutoring/tutors{query}");
        var bookingsTask = api.GetAsync<List<BookingDto>>("api/tutoring/bookings/my");
        var optionsTask = api.GetAsync<RegistrationOptionsDto>("api/profiles/options", anonymous: true);
        var followingTask = api.GetAsync<List<LookupDto>>("api/profiles/following");
        var policyTask = api.GetAsync<CancelPolicyDto>("api/tutoring/cancellations/policy");
        await Task.WhenAll(tutorsTask, bookingsTask, optionsTask, followingTask, policyTask);

        var tutorsRes = tutorsTask.Result;
        var bookingsRes = bookingsTask.Result;
        if (!tutorsRes.Success)
            ViewData["Error"] = tutorsRes.Error;
        else if (!bookingsRes.Success)
            ViewData["Error"] = bookingsRes.Error;

        ViewBag.MyBookings = bookingsRes.Success ? (bookingsRes.Value ?? []) : new List<BookingDto>();
        ViewBag.Subjects = optionsTask.Result.Success ? (optionsTask.Result.Value?.Subjects ?? []) : new List<LookupDto>();
        ViewBag.FollowedTeacherIds = followingTask.Result.Success && followingTask.Result.Value != null
            ? followingTask.Result.Value.Select(x => x.Id).ToHashSet()
            : new HashSet<int>();
        ViewBag.CancelPolicy = policyTask.Result.Success ? policyTask.Result.Value : null;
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
                ? $"Đã gửi yêu cầu hủy đúng hạn (dự kiến hoàn {res.Value.SoTienDuocHoan:N0}đ) chờ Admin phê duyệt."
                : "Đã gửi yêu cầu hủy sát giờ (hoàn 0đ theo chính sách) chờ Admin phê duyệt.";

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
    public async Task<IActionResult> ToggleFollow(
        int teacherId,
        bool currentlyFollowing,
        int? subjectId = null,
        string? search = null,
        decimal? maxPrice = null,
        int? maMonHoc = null)
    {
        var res = currentlyFollowing
            ? await api.DeleteAsync($"api/profiles/following/{teacherId}")
            : await api.PutAsync<object>($"api/profiles/following/{teacherId}");

        if (!res.Success)
            TempData["Error"] = res.Error;
        else
            TempData["Success"] = currentlyFollowing ? "Đã bỏ theo dõi giáo viên." : "Đã theo dõi giáo viên thành công!";

        var effectiveSubjectId = maMonHoc ?? subjectId;
        return RedirectToAction(nameof(Index), new { maMonHoc = effectiveSubjectId, search, maxPrice });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult JoinSession(int maPhienHoc)
    {
        return Redirect($"/Classroom/Room/{maPhienHoc}");
    }
}
