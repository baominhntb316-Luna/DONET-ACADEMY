using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Enums;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

public sealed record AdminTutoringSlotsVm(
    List<SlotDto> Slots,
    List<BookingDto> Bookings,
    List<LookupDto> Subjects,
    List<LookupDto> Teachers,
    string ActiveTab,
    int? TeacherId,
    int? SubjectId,
    string? Status,
    DateTime? FromDate,
    DateTime? ToDate);

public sealed record AdminTutoringSessionsVm(
    List<SessionDto> Sessions,
    int? MaDatLich,
    string? Status,
    DateTime? FromDate,
    DateTime? ToDate);

public sealed record AdminTutoringReviewsVm(
    List<ReviewDto> Reviews,
    List<LookupDto> Teachers,
    int? MaDatLich,
    int? TeacherId,
    int? MinStars,
    int? MaxStars);

/// <summary>
/// TV4 — Quản trị Gia sư 1-1: Lịch rảnh &amp; Đặt lịch, Phiên học 1-1 và Tra cứu đánh giá buổi học (Frontend BFF).
/// </summary>
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class TutoringController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Slots(
        int? teacherId,
        int? subjectId,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        string tab = "slots")
    {
        var activeTab = string.Equals(tab, "bookings", StringComparison.OrdinalIgnoreCase)
            ? "bookings"
            : "slots";

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            ViewData["Error"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc.";

        var trimmedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        string? effectiveSlotStatus = null;
        string? effectiveBookingStatus = null;
        if (!string.IsNullOrEmpty(trimmedStatus))
        {
            if (activeTab == "slots" &&
                Enum.TryParse<TrangThaiLichRanh>(trimmedStatus, true, out var slotEnum) &&
                Enum.IsDefined(slotEnum))
            {
                effectiveSlotStatus = slotEnum.ToString();
                trimmedStatus = effectiveSlotStatus;
            }
            else if (activeTab == "bookings" &&
                Enum.TryParse<TrangThaiDatLich>(trimmedStatus, true, out var bookingEnum) &&
                Enum.IsDefined(bookingEnum))
            {
                effectiveBookingStatus = bookingEnum.ToString();
                trimmedStatus = effectiveBookingStatus;
            }
            else
            {
                trimmedStatus = null;
            }
        }

        var fromUtc = ToVnDayStartUtc(fromDate);
        var toUtc = ToVnDayEndUtc(toDate);

        var slotParams = new List<string>();
        if (teacherId.HasValue) slotParams.Add($"teacherId={teacherId.Value}");
        if (subjectId.HasValue) slotParams.Add($"subjectId={subjectId.Value}");
        if (!string.IsNullOrEmpty(effectiveSlotStatus))
            slotParams.Add($"status={Uri.EscapeDataString(effectiveSlotStatus)}");
        if (fromUtc.HasValue) slotParams.Add($"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToString("O"))}");
        if (toUtc.HasValue) slotParams.Add($"toUtc={Uri.EscapeDataString(toUtc.Value.ToString("O"))}");

        var bookingParams = new List<string>();
        if (teacherId.HasValue) bookingParams.Add($"teacherId={teacherId.Value}");
        if (!string.IsNullOrEmpty(effectiveBookingStatus))
            bookingParams.Add($"status={Uri.EscapeDataString(effectiveBookingStatus)}");
        if (fromUtc.HasValue) bookingParams.Add($"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToString("O"))}");
        if (toUtc.HasValue) bookingParams.Add($"toUtc={Uri.EscapeDataString(toUtc.Value.ToString("O"))}");

        var slotsUrl = "api/tutoring/schedule/admin" + (slotParams.Count > 0 ? "?" + string.Join("&", slotParams) : "");
        var bookingsUrl = "api/tutoring/bookings/admin" + (bookingParams.Count > 0 ? "?" + string.Join("&", bookingParams) : "");

        var slotsTask = api.GetAsync<List<SlotDto>>(slotsUrl);
        var bookingsTask = api.GetAsync<List<BookingDto>>(bookingsUrl);
        var optionsTask = api.GetAsync<RegistrationOptionsDto>("api/profiles/options", anonymous: true);
        var teachersTask = api.GetAsync<List<LookupDto>>("api/profiles/teachers", anonymous: true);
        await Task.WhenAll(slotsTask, bookingsTask, optionsTask, teachersTask);

        if (ViewData["Error"] == null)
        {
            if (!slotsTask.Result.Success) ViewData["Error"] = slotsTask.Result.Error;
            else if (!bookingsTask.Result.Success) ViewData["Error"] = bookingsTask.Result.Error;
        }

        var slots = slotsTask.Result.Success ? (slotsTask.Result.Value ?? []) : [];
        var bookings = bookingsTask.Result.Success ? (bookingsTask.Result.Value ?? []) : [];
        var subjects = optionsTask.Result.Success && optionsTask.Result.Value != null
            ? optionsTask.Result.Value.Subjects.ToList()
            : [];

        if (subjectId.HasValue)
        {
            var selectedSubjectName = subjects.FirstOrDefault(s => s.Id == subjectId.Value)?.Name
                ?? slots.FirstOrDefault(s => s.MaMonHoc == subjectId.Value)?.TenMonHoc;

            if (string.IsNullOrWhiteSpace(selectedSubjectName))
            {
                var adminSubjectsRes = await api.GetAsync<List<AdminSubjectDto>>("api/admin/academic/subjects");
                if (adminSubjectsRes.Success && adminSubjectsRes.Value != null)
                {
                    var foundSubject = adminSubjectsRes.Value.FirstOrDefault(s => s.MaMonHoc == subjectId.Value);
                    if (foundSubject != null)
                    {
                        selectedSubjectName = foundSubject.TenMonHoc;
                    }
                }
                else if (ViewData["Error"] == null)
                {
                    ViewData["Error"] = adminSubjectsRes.Error;
                }
            }

            if (!string.IsNullOrWhiteSpace(selectedSubjectName) && subjects.All(s => s.Id != subjectId.Value))
            {
                subjects.Add(new LookupDto(subjectId.Value, selectedSubjectName));
            }

            if (bookings.Count > 0)
            {
                bookings = !string.IsNullOrWhiteSpace(selectedSubjectName)
                    ? bookings
                        .Where(b => string.Equals(b.TenMonHoc, selectedSubjectName, StringComparison.OrdinalIgnoreCase))
                        .ToList()
                    : [];
            }
        }

        var teachers = MergeTeacherLookups(
            teachersTask.Result.Success ? teachersTask.Result.Value : null,
            slots.Select(s => (s.MaHoSoGiaoVien, s.TenGiaoVien)),
            bookings.Select(b => (b.MaHoSoGiaoVien, b.TenGiaoVien)));

        var vm = new AdminTutoringSlotsVm(
            slots,
            bookings,
            subjects,
            teachers,
            activeTab,
            teacherId,
            subjectId,
            trimmedStatus,
            fromDate,
            toDate);

        return View(vm);
    }

    public async Task<IActionResult> Sessions(
        int? maDatLich,
        string? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            ViewData["Error"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc.";

        var trimmedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        var fromUtc = ToVnDayStartUtc(fromDate);
        var toUtc = ToVnDayEndUtc(toDate);

        var queryParams = new List<string>();
        if (maDatLich.HasValue) queryParams.Add($"maDatLich={maDatLich.Value}");
        if (!string.IsNullOrEmpty(trimmedStatus) && Enum.TryParse<TrangThaiPhienHoc>(trimmedStatus, true, out _))
            queryParams.Add($"status={Uri.EscapeDataString(trimmedStatus)}");
        if (fromUtc.HasValue) queryParams.Add($"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToString("O"))}");
        if (toUtc.HasValue) queryParams.Add($"toUtc={Uri.EscapeDataString(toUtc.Value.ToString("O"))}");

        var url = "api/tutoring/sessions/admin" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        var res = await api.GetAsync<List<SessionDto>>(url);

        if (ViewData["Error"] == null && !res.Success)
            ViewData["Error"] = res.Error;

        var vm = new AdminTutoringSessionsVm(
            res.Success ? (res.Value ?? []) : [],
            maDatLich,
            trimmedStatus,
            fromDate,
            toDate);

        return View(vm);
    }

    public async Task<IActionResult> Reviews(
        int? maDatLich,
        int? teacherId,
        int? minStars,
        int? maxStars)
    {
        if (minStars.HasValue && maxStars.HasValue && minStars.Value > maxStars.Value)
            ViewData["Error"] = "Số sao tối thiểu không được lớn hơn số sao tối đa.";

        var queryParams = new List<string>();
        if (maDatLich.HasValue) queryParams.Add($"maDatLich={maDatLich.Value}");
        if (teacherId.HasValue) queryParams.Add($"teacherId={teacherId.Value}");
        if (minStars.HasValue && minStars.Value is >= 1 and <= 5) queryParams.Add($"minStars={minStars.Value}");
        if (maxStars.HasValue && maxStars.Value is >= 1 and <= 5) queryParams.Add($"maxStars={maxStars.Value}");

        var reviewsUrl = "api/tutoring/reviews/admin" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");

        var reviewsTask = api.GetAsync<List<ReviewDto>>(reviewsUrl);
        var teachersTask = api.GetAsync<List<LookupDto>>("api/profiles/teachers", anonymous: true);
        await Task.WhenAll(reviewsTask, teachersTask);

        if (ViewData["Error"] == null && !reviewsTask.Result.Success)
            ViewData["Error"] = reviewsTask.Result.Error;

        var reviews = reviewsTask.Result.Success ? (reviewsTask.Result.Value ?? []) : [];
        var teachers = MergeTeacherLookups(
            teachersTask.Result.Success ? teachersTask.Result.Value : null,
            reviews.Where(r => r.MaHoSoGiaoVien > 0).Select(r => (r.MaHoSoGiaoVien, r.TenGiaoVien)));

        var vm = new AdminTutoringReviewsVm(
            reviews,
            teachers,
            maDatLich,
            teacherId,
            minStars,
            maxStars);

        return View(vm);
    }

    private static DateTime? ToVnDayStartUtc(DateTime? vnDate) =>
        vnDate.HasValue
            ? DateTime.SpecifyKind(vnDate.Value.Date, DateTimeKind.Utc).AddHours(-7)
            : null;

    private static DateTime? ToVnDayEndUtc(DateTime? vnDate) =>
        vnDate.HasValue
            ? DateTime.SpecifyKind(vnDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc).AddHours(-7)
            : null;

    private static List<LookupDto> MergeTeacherLookups(
        List<LookupDto>? baseTeachers,
        params IEnumerable<(int Id, string Name)>[] extraSources)
    {
        var map = new Dictionary<int, string>();
        if (baseTeachers != null)
        {
            foreach (var t in baseTeachers)
            {
                if (t.Id > 0 && !string.IsNullOrWhiteSpace(t.Name))
                    map[t.Id] = t.Name;
            }
        }

        foreach (var source in extraSources)
        {
            foreach (var (id, name) in source)
            {
                if (id > 0 && !string.IsNullOrWhiteSpace(name) && !map.ContainsKey(id))
                    map[id] = name;
            }
        }

        return map
            .OrderBy(kv => kv.Value, StringComparer.CurrentCultureIgnoreCase)
            .Select(kv => new LookupDto(kv.Key, kv.Value))
            .ToList();
    }
}
