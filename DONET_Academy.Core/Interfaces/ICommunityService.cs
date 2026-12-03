using DONET_Academy.Core.Contracts;

namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ Diễn đàn Cộng đồng, Bình luận, Vote 1 phiếu/người và Kiểm duyệt Vi phạm (TV4 - Module 16).
/// </summary>
public interface ICommunityService
{
    Task<PagedResult<PostListItemDto>> GetPostsAsync(int? currentUserId, string? search = null, string sort = "newest", int page = 1, int pageSize = 10, CancellationToken ct = default);
    Task<Tv4ServiceResult<PostDetailDto>> GetPostDetailAsync(int? currentUserId, int maBaiDang, CancellationToken ct = default);
    Task<Tv4ServiceResult<PostListItemDto>> CreatePostAsync(int maNguoiDung, CreatePostRequest request, CancellationToken ct = default);
    Task<Tv4ServiceResult<PostDetailDto>> UpdatePostAsync(int maNguoiDung, bool isAdmin, int maBaiDang, UpdatePostRequest request, CancellationToken ct = default);
    Task<Tv4ServiceResult<bool>> SoftDeletePostAsync(int maNguoiDung, bool isAdmin, int maBaiDang, CancellationToken ct = default);

    Task<Tv4ServiceResult<CommentDto>> AddCommentAsync(int maNguoiDung, int maBaiDang, CreateCommentRequest request, CancellationToken ct = default);
    Task<Tv4ServiceResult<bool>> SoftDeleteCommentAsync(int maNguoiDung, bool isAdmin, int maBinhLuan, CancellationToken ct = default);

    Task<Tv4ServiceResult<VoteResultDto>> ToggleVoteAsync(int maNguoiDung, int maBaiDang, VoteRequest request, CancellationToken ct = default);

    Task<Tv4ServiceResult<ReportDto>> CreateReportAsync(int maNguoiDung, CreateReportRequest request, CancellationToken ct = default);
    Task<List<ReportDto>> GetReportsForAdminAsync(string? statusFilter = null, CancellationToken ct = default);
    Task<Tv4ServiceResult<ReportDto>> ResolveReportAsync(int adminUserId, int maBaoCao, ResolveReportRequest request, CancellationToken ct = default);
}
