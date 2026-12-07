using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tutoring;

[ApiController, Route("api/community")]
public sealed class CommunityController(
    ICommunityService communityService,
    ICurrentUserService currentUser) : ControllerBase
{
    private int? TryGetCurrentUserId()
    {
        var raw = User.FindFirst("donet:user")?.Value;
        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    [HttpGet("posts"), AllowAnonymous]
    public async Task<IActionResult> GetPosts(
        [FromQuery] string? search,
        [FromQuery] string sort = "newest",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default) =>
        Ok(await communityService.GetPostsAsync(TryGetCurrentUserId(), search, sort, page, pageSize, ct));

    [HttpGet("posts/{id:int}"), AllowAnonymous]
    public async Task<IActionResult> GetPostDetail(int id, CancellationToken ct)
    {
        var res = await communityService.GetPostDetailAsync(TryGetCurrentUserId(), id, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("posts"), Authorize]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request, CancellationToken ct)
    {
        var res = await communityService.CreatePostAsync(currentUser.GetCurrentUserId(), request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPut("posts/{id:int}"), Authorize]
    public async Task<IActionResult> UpdatePost(int id, [FromBody] UpdatePostRequest request, CancellationToken ct)
    {
        var res = await communityService.UpdatePostAsync(currentUser.GetCurrentUserId(), User.IsInRole(AppRoles.Admin), id, request, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpDelete("posts/{id:int}"), Authorize]
    public async Task<IActionResult> SoftDeletePost(int id, CancellationToken ct)
    {
        var res = await communityService.SoftDeletePostAsync(currentUser.GetCurrentUserId(), User.IsInRole(AppRoles.Admin), id, ct);
        return res.Success ? Ok(new ApiMessageDto(res.Message)) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("posts/{id:int}/comments"), Authorize]
    public async Task<IActionResult> AddComment(int id, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var res = await communityService.AddCommentAsync(currentUser.GetCurrentUserId(), id, request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpDelete("comments/{id:int}"), Authorize]
    public async Task<IActionResult> SoftDeleteComment(int id, CancellationToken ct)
    {
        var res = await communityService.SoftDeleteCommentAsync(currentUser.GetCurrentUserId(), User.IsInRole(AppRoles.Admin), id, ct);
        return res.Success ? Ok(new ApiMessageDto(res.Message)) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("posts/{id:int}/vote"), Authorize]
    public async Task<IActionResult> ToggleVote(int id, [FromBody] VoteRequest request, CancellationToken ct)
    {
        var res = await communityService.ToggleVoteAsync(currentUser.GetCurrentUserId(), id, request, ct);
        return res.Success ? Ok(res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }

    [HttpPost("reports"), Authorize]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportRequest request, CancellationToken ct)
    {
        var res = await communityService.CreateReportAsync(currentUser.GetCurrentUserId(), request, ct);
        return res.Success ? StatusCode(res.StatusCode, res.Data) : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
    }
}
