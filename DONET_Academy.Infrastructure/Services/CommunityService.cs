using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// Dịch vụ Diễn đàn Cộng đồng, Bình luận, Vote 1 phiếu/người và Kiểm duyệt Vi phạm (Module 16 — TV4).
/// </summary>
public sealed class CommunityService(
    ApplicationDbContext db,
    INotificationService notificationService,
    ILogger<CommunityService> logger) : ICommunityService
{
    private async Task SafeNotifyAsync(int maNguoiDung, string tieuDe, string noiDung)
    {
        try
        {
            await notificationService.TaoThongBaoAsync(maNguoiDung, tieuDe, noiDung);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không thể gửi thông báo tới người dùng #{UserId}", maNguoiDung);
        }
    }

    private static string Truncate(string text, int maxLen = 220)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLen) return text;
        return text[..maxLen].TrimEnd() + "...";
    }

    public async Task<PagedResult<PostListItemDto>> GetPostsAsync(int? currentUserId, string? search = null, string sort = "newest", int page = 1, int pageSize = 10, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.BaiDangs
            .AsNoTracking()
            .Include(b => b.NguoiDung)
            .Include(b => b.BinhLuans)
            .Include(b => b.Votes)
            .Where(b => !b.DaXoaAn && b.TrangThai);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(b => b.TieuDe.Contains(kw) || b.NoiDung.Contains(kw));
        }

        query = sort?.ToLowerInvariant() switch
        {
            "votes" => query.OrderByDescending(b => b.DiemVote).ThenByDescending(b => b.NgayDang),
            "views" => query.OrderByDescending(b => b.LuotXem).ThenByDescending(b => b.NgayDang),
            _ => query.OrderByDescending(b => b.NgayDang)
        };

        var total = await query.CountAsync(ct);
        var posts = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var items = posts.Select(p =>
        {
            var userVote = currentUserId.HasValue
                ? p.Votes.FirstOrDefault(v => v.MaNguoiDung == currentUserId.Value)?.DiemVote ?? 0
                : 0;
            var commentCount = p.BinhLuans.Count(c => !c.DaXoaAn);
            var voteSum = p.Votes.Sum(v => v.DiemVote);
            return new PostListItemDto(
                p.MaBaiDang,
                p.MaNguoiDung,
                p.NguoiDung?.HoTen ?? "Thành viên DONET",
                p.TieuDe,
                Truncate(p.NoiDung),
                p.NgayDang,
                p.LuotXem,
                voteSum,
                commentCount,
                userVote,
                currentUserId.HasValue && p.MaNguoiDung == currentUserId.Value);
        }).ToList();

        return new PagedResult<PostListItemDto>(items, total, page, pageSize);
    }

    public Task<Tv4ServiceResult<PostDetailDto>> GetPostDetailAsync(int? currentUserId, int maBaiDang, CancellationToken ct = default)
        => GetPostDetailInternalAsync(currentUserId, maBaiDang, incrementViews: true, ct);

    private async Task<Tv4ServiceResult<PostDetailDto>> GetPostDetailInternalAsync(int? currentUserId, int maBaiDang, bool incrementViews, CancellationToken ct)
    {
        var post = await db.BaiDangs
            .Include(b => b.NguoiDung)
            .Include(b => b.Votes)
            .Include(b => b.BinhLuans).ThenInclude(c => c.NguoiDung)
            .FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn && b.TrangThai, ct);

        if (post == null)
            return Tv4ServiceResult<PostDetailDto>.Fail("Bài đăng không tồn tại hoặc đã bị ẩn.", 404);

        if (incrementViews)
        {
            post.LuotXem += 1;
            await db.SaveChangesAsync(ct);
        }

        var userVote = currentUserId.HasValue
            ? post.Votes.FirstOrDefault(v => v.MaNguoiDung == currentUserId.Value)?.DiemVote ?? 0
            : 0;
        var voteSum = post.Votes.Sum(v => v.DiemVote);

        var comments = post.BinhLuans
            .Where(c => !c.DaXoaAn)
            .OrderBy(c => c.NgayBinhLuan)
            .Select(c => new CommentDto(
                c.MaBinhLuan,
                c.MaBaiDang,
                c.MaNguoiDung,
                c.NguoiDung?.HoTen ?? "Thành viên DONET",
                c.NoiDung,
                c.NgayBinhLuan,
                currentUserId.HasValue && c.MaNguoiDung == currentUserId.Value))
            .ToList();

        return Tv4ServiceResult<PostDetailDto>.Ok(new PostDetailDto(
            post.MaBaiDang,
            post.MaNguoiDung,
            post.NguoiDung?.HoTen ?? "Thành viên DONET",
            post.TieuDe,
            post.NoiDung,
            post.NgayDang,
            post.LuotXem,
            voteSum,
            userVote,
            currentUserId.HasValue && post.MaNguoiDung == currentUserId.Value,
            comments));
    }

    public async Task<Tv4ServiceResult<PostListItemDto>> CreatePostAsync(int maNguoiDung, CreatePostRequest request, CancellationToken ct = default)
    {
        var tieuDe = (request.TieuDe ?? string.Empty).Trim();
        var noiDung = (request.NoiDung ?? string.Empty).Trim();
        if (tieuDe.Length < 5)
            return Tv4ServiceResult<PostListItemDto>.Fail("Tiêu đề bài viết phải có ít nhất 5 ký tự (không tính khoảng trắng).", 400);
        if (noiDung.Length < 10)
            return Tv4ServiceResult<PostListItemDto>.Fail("Nội dung bài viết phải có ít nhất 10 ký tự (không tính khoảng trắng).", 400);

        var author = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == maNguoiDung, ct);
        if (author == null)
            return Tv4ServiceResult<PostListItemDto>.Fail("Không tìm thấy thông tin người dùng.", 404);

        var post = new BaiDang
        {
            MaNguoiDung = maNguoiDung,
            TieuDe = tieuDe,
            NoiDung = noiDung,
            NgayDang = DateTime.UtcNow,
            LuotXem = 0,
            DiemVote = 0,
            DaXoaAn = false,
            TrangThai = true
        };
        db.BaiDangs.Add(post);
        await db.SaveChangesAsync(ct);

        return Tv4ServiceResult<PostListItemDto>.Ok(
            new PostListItemDto(
                post.MaBaiDang,
                post.MaNguoiDung,
                author.HoTen,
                post.TieuDe,
                Truncate(post.NoiDung),
                post.NgayDang,
                0, 0, 0, 0, true),
            "Đăng bài viết cộng đồng thành công!",
            201);
    }

    public async Task<Tv4ServiceResult<PostDetailDto>> UpdatePostAsync(int maNguoiDung, bool isAdmin, int maBaiDang, UpdatePostRequest request, CancellationToken ct = default)
    {
        var tieuDe = (request.TieuDe ?? string.Empty).Trim();
        var noiDung = (request.NoiDung ?? string.Empty).Trim();
        if (tieuDe.Length < 5)
            return Tv4ServiceResult<PostDetailDto>.Fail("Tiêu đề bài viết phải có ít nhất 5 ký tự (không tính khoảng trắng).", 400);
        if (noiDung.Length < 10)
            return Tv4ServiceResult<PostDetailDto>.Fail("Nội dung bài viết phải có ít nhất 10 ký tự (không tính khoảng trắng).", 400);

        var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn, ct);
        if (post == null)
            return Tv4ServiceResult<PostDetailDto>.Fail("Không tìm thấy bài viết.", 404);
        if (post.MaNguoiDung != maNguoiDung && !isAdmin)
            return Tv4ServiceResult<PostDetailDto>.Fail("Bạn không có quyền chỉnh sửa bài viết này.", 403);

        post.TieuDe = tieuDe;
        post.NoiDung = noiDung;
        await db.SaveChangesAsync(ct);

        return await GetPostDetailInternalAsync(maNguoiDung, maBaiDang, incrementViews: false, ct);
    }

    public async Task<Tv4ServiceResult<bool>> SoftDeletePostAsync(int maNguoiDung, bool isAdmin, int maBaiDang, CancellationToken ct = default)
    {
        var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn, ct);
        if (post == null)
            return Tv4ServiceResult<bool>.Fail("Không tìm thấy bài viết.", 404);
        if (post.MaNguoiDung != maNguoiDung && !isAdmin)
            return Tv4ServiceResult<bool>.Fail("Bạn không có quyền xóa bài viết này.", 403);

        post.DaXoaAn = true;
        post.TrangThai = false;
        await db.SaveChangesAsync(ct);
        return Tv4ServiceResult<bool>.Ok(true, "Đã xóa ẩn bài viết thành công.");
    }

    public async Task<Tv4ServiceResult<CommentDto>> AddCommentAsync(int maNguoiDung, int maBaiDang, CreateCommentRequest request, CancellationToken ct = default)
    {
        var noiDung = (request.NoiDung ?? string.Empty).Trim();
        if (noiDung.Length < 2)
            return Tv4ServiceResult<CommentDto>.Fail("Nội dung bình luận tối thiểu 2 ký tự (không tính khoảng trắng).", 400);

        var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn && b.TrangThai, ct);
        if (post == null)
            return Tv4ServiceResult<CommentDto>.Fail("Bài viết không tồn tại hoặc đã bị ẩn.", 404);

        var author = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == maNguoiDung, ct);
        if (author == null)
            return Tv4ServiceResult<CommentDto>.Fail("Không tìm thấy người dùng.", 404);

        var comment = new BinhLuan
        {
            MaBaiDang = maBaiDang,
            MaNguoiDung = maNguoiDung,
            NoiDung = noiDung,
            NgayBinhLuan = DateTime.UtcNow,
            DaXoaAn = false
        };
        db.BinhLuans.Add(comment);
        await db.SaveChangesAsync(ct);

        if (post.MaNguoiDung != maNguoiDung)
        {
            await SafeNotifyAsync(post.MaNguoiDung,
                "Bài viết của bạn có bình luận mới",
                $"{author.HoTen} vừa bình luận trong bài viết \"{Truncate(post.TieuDe, 80)}\".");
        }

        return Tv4ServiceResult<CommentDto>.Ok(
            new CommentDto(comment.MaBinhLuan, comment.MaBaiDang, comment.MaNguoiDung, author.HoTen, comment.NoiDung, comment.NgayBinhLuan, true),
            "Đã đăng bình luận.",
            201);
    }

    public async Task<Tv4ServiceResult<bool>> SoftDeleteCommentAsync(int maNguoiDung, bool isAdmin, int maBinhLuan, CancellationToken ct = default)
    {
        var comment = await db.BinhLuans.FirstOrDefaultAsync(c => c.MaBinhLuan == maBinhLuan && !c.DaXoaAn, ct);
        if (comment == null)
            return Tv4ServiceResult<bool>.Fail("Không tìm thấy bình luận.", 404);
        if (comment.MaNguoiDung != maNguoiDung && !isAdmin)
            return Tv4ServiceResult<bool>.Fail("Bạn không có quyền xóa bình luận này.", 403);

        comment.DaXoaAn = true;
        await db.SaveChangesAsync(ct);
        return Tv4ServiceResult<bool>.Ok(true, "Đã xóa ẩn bình luận.");
    }

    public async Task<Tv4ServiceResult<VoteResultDto>> ToggleVoteAsync(int maNguoiDung, int maBaiDang, VoteRequest request, CancellationToken ct = default)
    {
        if (request.DiemVote != 1 && request.DiemVote != -1)
            return Tv4ServiceResult<VoteResultDto>.Fail("Giá trị vote phải là +1 hoặc -1.", 400);

        var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn && b.TrangThai, ct);
        if (post == null)
            return Tv4ServiceResult<VoteResultDto>.Fail("Bài viết không tồn tại hoặc đã bị ẩn.", 404);

        var existing = await db.Votes.FindAsync([maBaiDang, maNguoiDung], ct);
        int finalUserVote;

        if (existing == null)
        {
            db.Votes.Add(new Vote { MaBaiDang = maBaiDang, MaNguoiDung = maNguoiDung, DiemVote = request.DiemVote });
            finalUserVote = request.DiemVote;
        }
        else if (existing.DiemVote == request.DiemVote)
        {
            // Bấm lại đúng nút đã vote -> hủy vote (toggle về 0)
            db.Votes.Remove(existing);
            finalUserVote = 0;
        }
        else
        {
            // Chuyển chiều vote (+1 <-> -1)
            existing.DiemVote = request.DiemVote;
            finalUserVote = request.DiemVote;
        }

        await db.SaveChangesAsync(ct);

        post.DiemVote = await db.Votes.Where(v => v.MaBaiDang == maBaiDang).SumAsync(v => v.DiemVote, ct);
        await db.SaveChangesAsync(ct);

        return Tv4ServiceResult<VoteResultDto>.Ok(new VoteResultDto(maBaiDang, post.DiemVote, finalUserVote), "Đã cập nhật bình chọn.");
    }

    public async Task<Tv4ServiceResult<ReportDto>> CreateReportAsync(int maNguoiDung, CreateReportRequest request, CancellationToken ct = default)
    {
        var loai = (request.LoaiDoiTuong ?? string.Empty).Trim();
        var lyDo = (request.LyDo ?? string.Empty).Trim();
        if (loai is not ("BaiDang" or "BinhLuan" or "NguoiDung"))
            return Tv4ServiceResult<ReportDto>.Fail("Loại đối tượng báo cáo không hợp lệ (chỉ nhận BaiDang, BinhLuan hoặc NguoiDung).", 400);
        if (lyDo.Length < 5)
            return Tv4ServiceResult<ReportDto>.Fail("Vui lòng mô tả lý do báo cáo tối thiểu 5 ký tự.", 400);

        var duplicatePending = await db.BaoCaoViPhams.AnyAsync(r =>
            r.MaNguoiDungBaoCao == maNguoiDung &&
            r.LoaiDoiTuong == loai &&
            r.MaDoiTuong == request.MaDoiTuong &&
            r.TrangThai == TrangThaiBaoCao.ChoXuLy, ct);

        if (duplicatePending)
            return Tv4ServiceResult<ReportDto>.Fail("Bạn đã gửi báo cáo cho nội dung này và đang chờ Admin xử lý.", 409);

        string? excerpt = null;
        if (loai == "BaiDang")
        {
            var post = await db.BaiDangs.AsNoTracking().FirstOrDefaultAsync(b => b.MaBaiDang == request.MaDoiTuong, ct);
            if (post == null) return Tv4ServiceResult<ReportDto>.Fail("Bài viết được báo cáo không tồn tại.", 404);
            excerpt = post.TieuDe;
        }
        else if (loai == "BinhLuan")
        {
            var comment = await db.BinhLuans.AsNoTracking().FirstOrDefaultAsync(c => c.MaBinhLuan == request.MaDoiTuong, ct);
            if (comment == null) return Tv4ServiceResult<ReportDto>.Fail("Bình luận được báo cáo không tồn tại.", 404);
            excerpt = Truncate(comment.NoiDung, 120);
        }
        else if (loai == "NguoiDung")
        {
            var targetUser = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == request.MaDoiTuong, ct);
            if (targetUser == null) return Tv4ServiceResult<ReportDto>.Fail("Người dùng được báo cáo không tồn tại.", 404);
            excerpt = targetUser.HoTen;
        }

        var report = new BaoCaoViPham
        {
            MaNguoiDungBaoCao = maNguoiDung,
            LoaiDoiTuong = loai,
            MaDoiTuong = request.MaDoiTuong,
            LyDo = lyDo,
            TrangThai = TrangThaiBaoCao.ChoXuLy,
            DaXuLy = false,
            NgayTao = DateTime.UtcNow
        };
        db.BaoCaoViPhams.Add(report);
        await db.SaveChangesAsync(ct);

        var reporterName = await db.NguoiDungs.AsNoTracking()
            .Where(n => n.MaNguoiDung == maNguoiDung)
            .Select(n => n.HoTen)
            .FirstOrDefaultAsync(ct) ?? "Thành viên";

        return Tv4ServiceResult<ReportDto>.Ok(
            new ReportDto(report.MaBaoCao, reporterName, report.LoaiDoiTuong, report.MaDoiTuong, excerpt, report.LyDo, report.TrangThai.ToString(), report.GhiChuXuLy, report.NgayTao),
            "Cảm ơn bạn! Báo cáo vi phạm đã được gửi tới Tổ kiểm duyệt DONET.",
            201);
    }

    public async Task<List<ReportDto>> GetReportsForAdminAsync(string? statusFilter = null, CancellationToken ct = default)
    {
        var query = db.BaoCaoViPhams
            .AsNoTracking()
            .Include(r => r.NguoiDungBaoCao)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(statusFilter) && Enum.TryParse<TrangThaiBaoCao>(statusFilter, true, out var statusEnum))
            query = query.Where(r => r.TrangThai == statusEnum);

        var reports = await query.OrderByDescending(r => r.NgayTao).ToListAsync(ct);

        var postIds = reports.Where(r => r.LoaiDoiTuong == "BaiDang").Select(r => r.MaDoiTuong).Distinct().ToList();
        var commentIds = reports.Where(r => r.LoaiDoiTuong == "BinhLuan").Select(r => r.MaDoiTuong).Distinct().ToList();

        var postTitles = await db.BaiDangs.AsNoTracking()
            .Where(b => postIds.Contains(b.MaBaiDang))
            .ToDictionaryAsync(b => b.MaBaiDang, b => b.TieuDe + (b.DaXoaAn ? " [Đã ẩn]" : ""), ct);

        var commentTexts = await db.BinhLuans.AsNoTracking()
            .Where(c => commentIds.Contains(c.MaBinhLuan))
            .ToDictionaryAsync(c => c.MaBinhLuan, c => Truncate(c.NoiDung, 100) + (c.DaXoaAn ? " [Đã ẩn]" : ""), ct);

        return reports.Select(r =>
        {
            string? excerpt = r.LoaiDoiTuong switch
            {
                "BaiDang" => postTitles.GetValueOrDefault(r.MaDoiTuong, $"Bài đăng #{r.MaDoiTuong}"),
                "BinhLuan" => commentTexts.GetValueOrDefault(r.MaDoiTuong, $"Bình luận #{r.MaDoiTuong}"),
                _ => $"Đối tượng #{r.MaDoiTuong}"
            };

            return new ReportDto(
                r.MaBaoCao,
                r.NguoiDungBaoCao?.HoTen ?? "Thành viên",
                r.LoaiDoiTuong,
                r.MaDoiTuong,
                excerpt,
                r.LyDo,
                r.TrangThai.ToString(),
                r.GhiChuXuLy,
                r.NgayTao);
        }).ToList();
    }

    public async Task<Tv4ServiceResult<ReportDto>> ResolveReportAsync(int adminUserId, int maBaoCao, ResolveReportRequest request, CancellationToken ct = default)
    {
        var report = await db.BaoCaoViPhams
            .Include(r => r.NguoiDungBaoCao)
            .FirstOrDefaultAsync(r => r.MaBaoCao == maBaoCao, ct);

        if (report == null)
            return Tv4ServiceResult<ReportDto>.Fail("Không tìm thấy báo cáo vi phạm.", 404);
        if (report.TrangThai != TrangThaiBaoCao.ChoXuLy)
            return Tv4ServiceResult<ReportDto>.Fail("Báo cáo này đã được xử lý trước đó.", 409);

        string? excerpt = null;
        int? targetAuthorId = null;

        if (report.LoaiDoiTuong == "BaiDang")
        {
            var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == report.MaDoiTuong, ct);
            if (post != null)
            {
                excerpt = post.TieuDe;
                targetAuthorId = post.MaNguoiDung;
                if (request.HideContent)
                {
                    post.DaXoaAn = true;
                    post.TrangThai = false;
                }
            }
        }
        else if (report.LoaiDoiTuong == "BinhLuan")
        {
            var comment = await db.BinhLuans.FirstOrDefaultAsync(c => c.MaBinhLuan == report.MaDoiTuong, ct);
            if (comment != null)
            {
                excerpt = Truncate(comment.NoiDung, 100);
                targetAuthorId = comment.MaNguoiDung;
                if (request.HideContent)
                    comment.DaXoaAn = true;
            }
        }

        report.TrangThai = request.HideContent ? TrangThaiBaoCao.DaXuLy : TrangThaiBaoCao.TuChoi;
        report.DaXuLy = true;
        report.AdminXuLy = adminUserId;
        report.GhiChuXuLy = request.GhiChuXuLy?.Trim();

        await db.SaveChangesAsync(ct);

        if (request.HideContent && targetAuthorId.HasValue && targetAuthorId.Value > 0)
        {
            await SafeNotifyAsync(targetAuthorId.Value,
                "Nội dung cộng đồng đã bị ẩn do vi phạm",
                $"Nội dung ({report.LoaiDoiTuong} #{report.MaDoiTuong}) của bạn đã bị Tổ kiểm duyệt ẩn. Lý do: {report.GhiChuXuLy ?? report.LyDo}");
        }

        await SafeNotifyAsync(report.MaNguoiDungBaoCao,
            "Kết quả xử lý báo cáo vi phạm",
            request.HideContent
                ? $"Báo cáo #{report.MaBaoCao} của bạn đã được xác nhận và ẩn nội dung vi phạm. Cảm ơn bạn đã góp phần xây dựng cộng đồng DONET!"
                : $"Báo cáo #{report.MaBaoCao} của bạn đã được xem xét nhưng chưa đủ cơ sở vi phạm.");

        return Tv4ServiceResult<ReportDto>.Ok(
            new ReportDto(
                report.MaBaoCao,
                report.NguoiDungBaoCao?.HoTen ?? "Thành viên",
                report.LoaiDoiTuong,
                report.MaDoiTuong,
                excerpt,
                report.LyDo,
                report.TrangThai.ToString(),
                report.GhiChuXuLy,
                report.NgayTao),
            request.HideContent ? "Đã ẩn nội dung vi phạm và hoàn tất báo cáo." : "Đã bỏ qua báo cáo.");
    }
}
