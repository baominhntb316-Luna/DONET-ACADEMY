using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Admin.Controllers;

/// <summary>TV2 — tiện ích chung cho các trang Admin học thuật: gọi API và đặt TempData thông báo.</summary>
public abstract class Tv2AdminControllerBase(Tv1ApiClient api) : Controller
{
    protected Tv1ApiClient Api => api;

    /// <summary>Thao tác trả về thông điệp (ApiMessageDto) → hiển thị đúng thông điệp Backend.</summary>
    protected async Task<bool> RunMessageAsync(Task<ApiResult<ApiMessageDto>> call, string fallback)
    {
        var r = await call;
        TempData[r.Success ? "Success" : "Error"] = r.Success ? (r.Value?.Message is { Length: > 0 } m ? m : fallback) : r.Error;
        return r.Success;
    }

    /// <summary>Thao tác trả về dữ liệu → hiển thị thông điệp cố định khi thành công.</summary>
    protected async Task<ApiResult<T>> RunAsync<T>(Task<ApiResult<T>> call, string successMessage)
    {
        var r = await call;
        TempData[r.Success ? "Success" : "Error"] = r.Success ? successMessage : r.Error;
        return r;
    }

    protected async Task<List<AdminSubjectDto>> LoadSubjectsAsync()
    {
        var r = await api.GetAsync<List<AdminSubjectDto>>("api/admin/academic/subjects");
        if (!r.Success) ViewData["Error"] = r.Error;
        return r.Value ?? [];
    }

    protected async Task<List<AdminGradeDto>> LoadGradesAsync()
    {
        var r = await api.GetAsync<List<AdminGradeDto>>("api/admin/academic/grades");
        if (!r.Success) ViewData["Error"] = r.Error;
        return r.Value ?? [];
    }
}

/// <summary>Khối lớp &amp; Môn học.</summary>
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class AcademicCatalogController(Tv1ApiClient api) : Tv2AdminControllerBase(api)
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Grades = await LoadGradesAsync();
        return View(await LoadSubjectsAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGrade(SaveGradeRequest request)
    {
        await RunAsync(Api.PostAsync<AdminGradeDto>("api/admin/academic/grades", request), "Đã thêm khối lớp.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateGrade(int id, SaveGradeRequest request)
    {
        await RunAsync(Api.PutAsync<AdminGradeDto>($"api/admin/academic/grades/{id}", request), "Đã cập nhật khối lớp.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGrade(int id)
    {
        await RunMessageAsync(Api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"api/admin/academic/grades/{id}"), "Đã xóa khối lớp.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSubject(SaveSubjectRequest request)
    {
        await RunAsync(Api.PostAsync<AdminSubjectDto>("api/admin/academic/subjects", request), "Đã thêm môn học.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSubject(int id, SaveSubjectRequest request)
    {
        await RunAsync(Api.PutAsync<AdminSubjectDto>($"api/admin/academic/subjects/{id}", request), "Đã cập nhật môn học.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubjectStatus(int id, bool trangThai)
    {
        await RunMessageAsync(Api.PutAsync<ApiMessageDto>($"api/admin/academic/subjects/{id}/status", new SetStatusRequest(trangThai)), "Đã cập nhật trạng thái môn học.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        await RunMessageAsync(Api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"api/admin/academic/subjects/{id}"), "Đã xóa môn học.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>Tổ hợp môn: mặc định (thêm/sửa/ẩn) và tổ hợp học sinh tự tạo (chỉ xem).</summary>
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class CombinationsController(Tv1ApiClient api) : Tv2AdminControllerBase(api)
{
    public async Task<IActionResult> Index(string? tab)
    {
        var laTuTao = string.Equals(tab, "TuTao", StringComparison.OrdinalIgnoreCase);
        ViewBag.Tab = laTuTao ? "TuTao" : "MacDinh";
        var r = await Api.GetAsync<List<AdminCombinationDto>>($"api/admin/academic/combinations?loai={(laTuTao ? "TuTao" : "MacDinh")}");
        if (!r.Success) ViewData["Error"] = r.Error;
        ViewBag.Subjects = laTuTao ? new List<AdminSubjectDto>() : await LoadSubjectsAsync();
        return View(r.Value ?? []);
    }

    public async Task<IActionResult> Students(int id, string? ten)
    {
        var r = await Api.GetAsync<List<AdminCombinationStudentDto>>($"api/admin/academic/combinations/{id}/students");
        if (!r.Success) ViewData["Error"] = r.Error;
        ViewBag.TenToHop = ten;
        return View(r.Value ?? []);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveDefaultCombinationRequest request)
    {
        await RunAsync(Api.PostAsync<AdminCombinationDto>("api/admin/academic/combinations", request), "Đã thêm tổ hợp mặc định.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, SaveDefaultCombinationRequest request)
    {
        var r = await RunAsync(Api.PutAsync<AdminCombinationDto>($"api/admin/academic/combinations/{id}", request), "Đã cập nhật tổ hợp.");
        // Tổ hợp đang có học sinh chọn: nhắc Admin rằng đổi môn sẽ đổi luôn bộ môn của các học sinh đó.
        if (r.Success && r.Value is { SoHocSinhChon: > 0 } t)
            TempData["Success"] = $"Đã cập nhật tổ hợp. Lưu ý: {t.SoHocSinhChon} học sinh đang chọn tổ hợp này — nếu bạn vừa đổi môn, " +
                                  "bộ môn, gợi ý và bộ lọc khóa học của họ cũng đổi theo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await RunMessageAsync(Api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"api/admin/academic/combinations/{id}"), "Đã xóa tổ hợp.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, bool trangThai)
    {
        await RunMessageAsync(Api.PutAsync<ApiMessageDto>($"api/admin/academic/combinations/{id}/status", new SetStatusRequest(trangThai)), "Đã cập nhật trạng thái tổ hợp.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>Khóa học tri thức: tạo/sửa, chương, bài học, phát hành, theo dõi học viên.</summary>
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class CoursesController(Tv1ApiClient api, IWebHostEnvironment env) : Tv2AdminControllerBase(api)
{
    public async Task<IActionResult> Index()
    {
        var r = await Api.GetAsync<List<AdminCourseListItemDto>>("api/admin/academic/courses");
        if (!r.Success) ViewData["Error"] = r.Error;
        return View(r.Value ?? []);
    }

    /// <summary>
    /// Ô giá (input type=number) luôn gửi dạng 150000 hoặc 1500.5 (dấu chấm thập phân). Model binding dùng văn hóa vi-VN
    /// sẽ hiểu dấu chấm là phân cách hàng nghìn (1500.5 → 15005), nên đọc lại giá trị gốc theo InvariantCulture.
    /// </summary>
    private bool TryReadPrice(SaveCourseRequest request, out SaveCourseRequest fixedRequest)
    {
        fixedRequest = request;
        var raw = Request.Form["GiaTien"].ToString().Trim();
        if (!decimal.TryParse(raw, System.Globalization.NumberStyles.AllowDecimalPoint | System.Globalization.NumberStyles.AllowLeadingSign,
                System.Globalization.CultureInfo.InvariantCulture, out var gia))
            return false;
        fixedRequest = request with { GiaTien = gia };
        return true;
    }

    private async Task LoadFormListsAsync()
    {
        ViewBag.Subjects = await LoadSubjectsAsync();
        ViewBag.Grades = await LoadGradesAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadFormListsAsync();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveCourseRequest request)
    {
        if (!TryReadPrice(request, out request))
        {
            ViewData["Error"] = "Giá phải là số nguyên VND, chỉ gồm chữ số (ví dụ 150000).";
            await LoadFormListsAsync();
            ViewBag.Draft = request;
            return View();
        }
        var r = await Api.PostAsync<AdminCourseDetailDto>("api/admin/academic/courses", request);
        if (r.Success && r.Value != null)
        {
            TempData["Success"] = "Đã tạo khóa học (chưa phát hành). Thêm chương và bài học rồi bấm Phát hành.";
            return RedirectToAction(nameof(Edit), new { id = r.Value.MaKhoaHoc });
        }
        ViewData["Error"] = r.Error;
        await LoadFormListsAsync();
        ViewBag.Draft = request;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await Api.GetAsync<AdminCourseDetailDto>($"api/admin/academic/courses/{id}");
        if (!r.Success || r.Value == null)
        {
            TempData["Error"] = r.Error;
            return RedirectToAction(nameof(Index));
        }
        await LoadFormListsAsync();
        return View(r.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, SaveCourseRequest request, string? giaCu)
    {
        if (!TryReadPrice(request, out request))
        {
            TempData["Error"] = "Giá phải là số nguyên VND, chỉ gồm chữ số (ví dụ 150000).";
            return RedirectToAction(nameof(Edit), new { id });
        }
        var doiGia = decimal.TryParse(giaCu, System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var cu) && cu != request.GiaTien;
        await RunAsync(Api.PutAsync<AdminCourseDetailDto>($"api/admin/academic/courses/{id}", request),
            doiGia ? "Đã lưu khóa học. Giá mới chỉ áp dụng cho lượt mua sau; học sinh đã mua giữ nguyên giá đã chốt." : "Đã lưu thông tin khóa học.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id, bool daPhatHanh, string? returnTo)
    {
        await RunMessageAsync(Api.PutAsync<ApiMessageDto>($"api/admin/academic/courses/{id}/publish", new SetPublishRequest(daPhatHanh)), "Đã cập nhật trạng thái phát hành.");
        return returnTo == "list" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await RunMessageAsync(Api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"api/admin/academic/courses/{id}"), "Đã xóa khóa học.");
        return ok ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>
    /// Chương/bài gửi lên phải thuộc ĐÚNG khóa đang sửa ({id} trên URL). Backend xử lý theo mã chương/bài, nên form bị sửa tay
    /// hoặc tab cũ có thể xóa/thêm nhầm sang khóa khác mà thông báo lại hiện trên trang khóa này.
    /// </summary>
    private async Task<string?> KiemTraThuocKhoaAsync(int id, int? chapterId = null, int? lessonId = null)
    {
        var r = await Api.GetAsync<AdminCourseDetailDto>($"api/admin/academic/courses/{id}");
        if (!r.Success || r.Value == null) return r.Error ?? "Không tìm thấy khóa học.";
        if (chapterId.HasValue && !r.Value.Chuongs.Any(c => c.MaChuongHoc == chapterId.Value))
            return "Chương này không thuộc khóa học đang sửa (có thể đã bị xóa). Hãy tải lại trang.";
        if (lessonId.HasValue && !r.Value.Chuongs.Any(c => c.BaiHocs.Any(b => b.MaBaiHoc == lessonId.Value)))
            return "Bài học này không thuộc khóa học đang sửa (có thể đã bị xóa). Hãy tải lại trang.";
        return null;
    }

    /// <summary>Ô số (thứ tự, thời lượng) nhập chữ → model binding bỏ qua âm thầm; báo lỗi thay vì lưu như để trống.</summary>
    private string? LoiNhapSo()
    {
        foreach (var (key, label) in new[] { ("ThuTu", "Thứ tự"), ("ThoiLuongPhut", "Thời lượng") })
            if (ModelState.Any(m => (m.Key == key || m.Key.EndsWith("." + key)) && m.Value is { Errors.Count: > 0 }))
                return $"{label} phải là số nguyên.";
        return null;
    }

    private IActionResult VeTrangSua(int id, string loi)
    {
        TempData["Error"] = loi;
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateChapter(int id, SaveChapterRequest request)
    {
        if (LoiNhapSo() is { } loiSo) return VeTrangSua(id, loiSo);
        await RunAsync(Api.PostAsync<AdminChapterDto>($"api/admin/academic/courses/{id}/chapters", request), "Đã thêm chương.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateChapter(int id, int chapterId, SaveChapterRequest request)
    {
        if (LoiNhapSo() is { } loiSo) return VeTrangSua(id, loiSo);
        if (await KiemTraThuocKhoaAsync(id, chapterId: chapterId) is { } loi) return VeTrangSua(id, loi);
        await RunAsync(Api.PutAsync<AdminChapterDto>($"api/admin/academic/chapters/{chapterId}", request), "Đã cập nhật chương.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChapter(int id, int chapterId)
    {
        if (await KiemTraThuocKhoaAsync(id, chapterId: chapterId) is { } loi) return VeTrangSua(id, loi);
        await RunMessageAsync(Api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"api/admin/academic/chapters/{chapterId}"), "Đã xóa chương.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLesson(int id, int chapterId, SaveLessonRequest request)
    {
        if (LoiNhapSo() is { } loiSo) return VeTrangSua(id, loiSo);
        if (await KiemTraThuocKhoaAsync(id, chapterId: chapterId) is { } loi) return VeTrangSua(id, loi);
        await RunAsync(Api.PostAsync<AdminLessonDto>($"api/admin/academic/chapters/{chapterId}/lessons", request), "Đã thêm bài học.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    private const long VideoUploadMaxBytes = 200L * 1024 * 1024;

    /// <summary>
    /// Tải video bài giảng từ máy Admin (.mp4/.webm, ≤ 200 MB) vào wwwroot/uploads/videos.
    /// Trả về đường dẫn /uploads/videos/&lt;guid&gt;.mp4 để form điền vào ô Link video; bấm Lưu bài học mới gắn vào bài.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(VideoUploadMaxBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = VideoUploadMaxBytes + 1024 * 1024)]
    public async Task<IActionResult> UploadVideo(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Chưa chọn file video." });
        if (file.Length > VideoUploadMaxBytes) return BadRequest(new { error = "Video vượt quá 200 MB." });
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".mp4" or ".webm")) return BadRequest(new { error = "Chỉ nhận video .mp4 hoặc .webm." });

        // Kiểm tra chữ ký file thật (không tin đuôi file): MP4 có "ftyp" ở byte 4–7, WebM bắt đầu bằng 1A 45 DF A3.
        var head = new byte[12];
        int read;
        await using (var s = file.OpenReadStream()) read = await s.ReadAtLeastAsync(head, head.Length, false, ct);
        var hopLe = ext == ".mp4"
            ? read >= 8 && head[4] == (byte)'f' && head[5] == (byte)'t' && head[6] == (byte)'y' && head[7] == (byte)'p'
            : read >= 4 && head[0] == 0x1A && head[1] == 0x45 && head[2] == 0xDF && head[3] == 0xA3;
        if (!hopLe) return BadRequest(new { error = "File không phải video MP4/WebM hợp lệ." });

        var dir = Path.Combine(env.WebRootPath ?? "wwwroot", "uploads", "videos");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + ext;
        var path = Path.Combine(dir, name);
        try
        {
            await using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await file.CopyToAsync(fs, ct);
        }
        catch
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            throw;
        }
        return Json(new { url = "/uploads/videos/" + name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLesson(int id, int lessonId, SaveLessonRequest request)
    {
        if (LoiNhapSo() is { } loiSo) return VeTrangSua(id, loiSo);
        if (await KiemTraThuocKhoaAsync(id, lessonId: lessonId) is { } loi) return VeTrangSua(id, loi);
        await RunAsync(Api.PutAsync<AdminLessonDto>($"api/admin/academic/lessons/{lessonId}", request), "Đã cập nhật bài học.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLesson(int id, int lessonId)
    {
        if (await KiemTraThuocKhoaAsync(id, lessonId: lessonId) is { } loi) return VeTrangSua(id, loi);
        await RunMessageAsync(Api.SendAsync<ApiMessageDto>(HttpMethod.Delete, $"api/admin/academic/lessons/{lessonId}"), "Đã xóa bài học.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Enrollments(int id)
    {
        var r = await Api.GetAsync<AdminCourseEnrollmentsDto>($"api/admin/academic/courses/{id}/enrollments");
        if (!r.Success || r.Value == null)
        {
            TempData["Error"] = r.Error;
            return RedirectToAction(nameof(Index));
        }
        return View(r.Value);
    }
}

/// <summary>Lượt hỏi AI Tutor của học sinh theo ngày (giờ Việt Nam).</summary>
[Area("Admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class AiUsageController(Tv1ApiClient api) : Tv2AdminControllerBase(api)
{
    public async Task<IActionResult> Index(DateTime? tuNgay, DateTime? denNgay, string? q)
    {
        var query = new List<string>();
        if (tuNgay.HasValue) query.Add($"tuNgay={tuNgay.Value:yyyy-MM-dd}");
        if (denNgay.HasValue) query.Add($"denNgay={denNgay.Value:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q.Trim())}");
        var path = "api/admin/academic/ai-usage" + (query.Count > 0 ? "?" + string.Join('&', query) : "");
        var r = await Api.GetAsync<AdminAiUsagePageDto>(path);
        if (!r.Success) ViewData["Error"] = r.Error;
        ViewBag.Q = q;
        return View(r.Value);
    }
}
