using System.Web;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Areas.Student.Controllers;

/// <summary>
/// TV4 (Minh) — Diễn đàn Cộng đồng, Bình luận, Vote 1 phiếu/người & Báo cáo vi phạm (Frontend BFF).
/// </summary>
[Area("Student"), Authorize(Roles = $"{AppRoles.Student},{AppRoles.Teacher},{AppRoles.Admin}")]
public sealed class CommunityController(BackendApiClient api) : Controller
{
    public async Task<IActionResult> Index(string? search, string sort = "newest", int page = 1)
    {
        var qs = HttpUtility.ParseQueryString(string.Empty);
        if (!string.IsNullOrWhiteSpace(search)) qs["search"] = search.Trim();
        qs["sort"] = string.IsNullOrWhiteSpace(sort) ? "newest" : sort;
        qs["page"] = Math.Max(1, page).ToString();
        qs["pageSize"] = "10";

        var res = await api.GetAsync<PagedResult<PostListItemDto>>($"api/community/posts?{qs}");
        if (!res.Success) ViewData["Error"] = res.Error;

        ViewBag.FilterSearch = search;
        ViewBag.FilterSort = sort;
        return View(res.Success && res.Value != null
            ? res.Value
            : new PagedResult<PostListItemDto>([], 0, 1, 10));
    }

    public async Task<IActionResult> Details(int id)
    {
        var res = await api.GetAsync<PostDetailDto>($"api/community/posts/{id}");
        if (!res.Success || res.Value == null)
        {
            TempData["Error"] = res.Error;
            return RedirectToAction(nameof(Index));
        }
        return View(res.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string tieuDe, string noiDung)
    {
        var res = await api.PostAsync<PostListItemDto>("api/community/posts", new CreatePostRequest(tieuDe, noiDung));
        if (!res.Success || res.Value == null)
        {
            TempData["Error"] = string.IsNullOrWhiteSpace(res.Error)
                ? "Không thể tạo bài viết lúc này. Vui lòng thử lại."
                : res.Error;
            return RedirectToAction(nameof(Index));
        }
        TempData["Success"] = "Đăng bài thảo luận cộng đồng thành công!";
        return RedirectToAction(nameof(Details), new { id = res.Value.MaBaiDang });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string tieuDe, string noiDung)
    {
        var res = await api.PutAsync<PostDetailDto>($"api/community/posts/{id}", new UpdatePostRequest(tieuDe, noiDung));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã cập nhật bài viết thành công.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var res = await api.DeleteAsync($"api/community/posts/{id}");
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã xóa bài viết thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, string noiDung)
    {
        var res = await api.PostAsync<CommentDto>($"api/community/posts/{id}/comments", new CreateCommentRequest(noiDung));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã gửi bình luận của bạn.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(int commentId, int postId)
    {
        var res = await api.DeleteAsync($"api/community/comments/{commentId}");
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã xóa bình luận.";
        return RedirectToAction(nameof(Details), new { id = postId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Vote(int id, [FromBody] VoteRequest request)
    {
        var res = await api.PostAsync<VoteResultDto>($"api/community/posts/{id}/vote", request);
        if (!res.Success)
            return StatusCode((int)res.Status, new { error = res.Error });
        return Ok(res.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(string loaiDoiTuong, int maDoiTuong, string lyDo, int? returnPostId)
    {
        var res = await api.PostAsync<ReportDto>("api/community/reports", new CreateReportRequest(loaiDoiTuong, maDoiTuong, lyDo));
        if (!res.Success) TempData["Error"] = res.Error;
        else TempData["Success"] = "Đã gửi báo cáo vi phạm tới Tổ kiểm duyệt DONET.";

        if (returnPostId.HasValue && returnPostId.Value > 0)
            return RedirectToAction(nameof(Details), new { id = returnPostId.Value });
        return RedirectToAction(nameof(Index));
    }
}
