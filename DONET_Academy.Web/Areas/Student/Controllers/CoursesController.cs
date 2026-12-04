using System.Web;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>
/// TV2 — Khóa học tri thức (Frontend BFF): danh sách, chi tiết, mua khóa học, vào học & đánh dấu hoàn thành.
/// Mọi kiểm tra quyền/giá/số dư nằm ở Backend; giao diện chỉ hiển thị.
/// </summary>
[Area("Student"), Authorize(Roles = Tv1Roles.Student)]
public sealed class CoursesController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index(int? monHocId, int? khoiLopId, bool mine = false)
    {
        var qs = HttpUtility.ParseQueryString(string.Empty);
        if (monHocId.HasValue) qs["maMonHoc"] = monHocId.Value.ToString();
        if (khoiLopId.HasValue) qs["maKhoiLop"] = khoiLopId.Value.ToString();
        if (mine) qs["chiKhoaCuaToi"] = "true";
        var query = qs.Count > 0 ? "?" + qs : string.Empty;

        var res = await api.GetAsync<CourseCatalogDto>($"api/academic/courses{query}");
        if (!res.Success || res.Value == null)
        {
            ViewData["Error"] = res.Error;
            return View(new CourseCatalogDto([], [], [], null, monHocId, khoiLopId, mine));
        }
        return View(res.Value);
    }

    public async Task<IActionResult> Details(int id)
    {
        var res = await api.GetAsync<CourseDetailDto>($"api/academic/courses/{id}");
        if (!res.Success || res.Value == null)
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Index));
        }
        return View(res.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Purchase(int id)
    {
        var res = await api.PostAsync<PurchaseCourseResultDto>($"api/academic/courses/{id}/purchase");
        if (!res.Success || res.Value == null)
        {
            TempData["Error"] = res.Error;
        }
        else
        {
            TempData["Success"] = res.Value.SoTienThanhToan > 0
                ? $"Mua khóa học thành công! Đã thanh toán {res.Value.SoTienThanhToan:N0}đ từ ví" +
                  (res.Value.SoDuConLai.HasValue ? $", số dư còn lại {res.Value.SoDuConLai.Value:N0}đ." : ".")
                : "Ghi danh khóa học miễn phí thành công! Bạn có thể vào học ngay.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <param name="id">Mã bài học.</param>
    /// <param name="khoaHoc">Mã khóa học (chỉ để quay lại trang chi tiết khi không được xem bài).</param>
    public async Task<IActionResult> Learn(int id, int? khoaHoc)
    {
        var res = await api.GetAsync<LessonDto>($"api/academic/lessons/{id}");
        if (!res.Success || res.Value == null)
        {
            TempData["Error"] = res.Error;
            return khoaHoc.HasValue
                ? RedirectToAction(nameof(Details), new { id = khoaHoc.Value })
                : RedirectToAction(nameof(Index));
        }
        return View(res.Value);
    }

    /// <summary>AJAX (tv2-courses.js): đánh dấu hoàn thành bài học, trả JSON tiến độ khóa học.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, [FromBody] CompleteLessonRequest? request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { error = ModelState.FirstErrorOr("Dữ liệu tiến độ không hợp lệ.") });

        var res = await api.PostAsync<LessonProgressDto>($"api/academic/lessons/{id}/complete", request ?? new CompleteLessonRequest(null));
        if (!res.Success)
            return StatusCode((int)res.Status, new { error = res.Error });
        return Ok(res.Value);
    }
}
