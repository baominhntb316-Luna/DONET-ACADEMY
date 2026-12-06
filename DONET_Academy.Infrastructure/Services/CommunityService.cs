using System.Collections.Concurrent;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// Dịch vụ Diễn đàn Cộng đồng, Bình luận, Vote 1 phiếu/người và Kiểm duyệt Vi phạm (Module 16 — TV4).
/// </summary>
public sealed class CommunityService(
    ApplicationDbContext db,
    IWalletService walletService,
    INotificationService notificationService,
    ILogger<CommunityService> logger) : ICommunityService
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> _postVoteLocks = new();

    private async Task SafeNotifyAsync(int maNguoiDung, string tieuDe, string noiDung, string? linkLienKet = null)
    {
        try
        {
            await notificationService.TaoThongBaoAsync(maNguoiDung, tieuDe, noiDung, linkLienKet);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không thể gửi thông báo tới người dùng #{UserId}", maNguoiDung);
        }
    }

    private static DateTime EnsureUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

    private async Task<bool> IsAdminUserAsync(int maNguoiDung, int? maTaiKhoan, CancellationToken ct)
    {
        if (maTaiKhoan.HasValue && await (
                from link in db.TaiKhoan_VaiTros.AsNoTracking()
                join role in db.VaiTros.AsNoTracking() on link.MaVaiTro equals role.MaVaiTro
                where link.MaTaiKhoan == maTaiKhoan.Value && role.TenVaiTro == Tv1Roles.Admin
                select link).AnyAsync(ct))
        {
            return true;
        }

        return await (
            from user in db.Users.AsNoTracking()
            join link in db.UserRoles.AsNoTracking() on user.Id equals link.UserId
            join role in db.Roles.AsNoTracking() on link.RoleId equals role.Id
            where user.MaNguoiDung == maNguoiDung && role.Name == Tv1Roles.Admin
            select link).AnyAsync(ct);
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

        var baseQuery = db.BaiDangs
            .AsNoTracking()
            .Where(b => !b.DaXoaAn && b.TrangThai);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            baseQuery = baseQuery.Where(b => b.TieuDe.Contains(kw) || b.NoiDung.Contains(kw));
        }

        var total = await baseQuery.CountAsync(ct);

        var ordered = sort?.ToLowerInvariant() switch
        {
            "votes" => baseQuery.OrderByDescending(b => b.Votes.Sum(v => (int?)v.DiemVote) ?? 0).ThenByDescending(b => b.NgayDang),
            "views" => baseQuery.OrderByDescending(b => b.LuotXem).ThenByDescending(b => b.NgayDang),
            _ => baseQuery.OrderByDescending(b => b.NgayDang)
        };

        var posts = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                b.MaBaiDang,
                b.MaNguoiDung,
                TenTacGia = b.NguoiDung != null ? b.NguoiDung.HoTen : "Thành viên DONET",
                b.TieuDe,
                b.NoiDung,
                b.NgayDang,
                b.LuotXem,
                DiemVote = b.Votes.Sum(v => (int?)v.DiemVote) ?? 0,
                SoBinhLuan = b.BinhLuans.Count(c => !c.DaXoaAn),
                UserVote = currentUserId.HasValue
                    ? (b.Votes.Where(v => v.MaNguoiDung == currentUserId.Value).Select(v => (int?)v.DiemVote).FirstOrDefault() ?? 0)
                    : 0
            })
            .ToListAsync(ct);

        var items = posts.Select(p => new PostListItemDto(
            p.MaBaiDang,
            p.MaNguoiDung,
            p.TenTacGia,
            p.TieuDe,
            Truncate(p.NoiDung),
            EnsureUtc(p.NgayDang),
            p.LuotXem,
            p.DiemVote,
            p.SoBinhLuan,
            p.UserVote,
            currentUserId.HasValue && p.MaNguoiDung == currentUserId.Value)).ToList();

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
                EnsureUtc(c.NgayBinhLuan),
                currentUserId.HasValue && c.MaNguoiDung == currentUserId.Value))
            .ToList();

        return Tv4ServiceResult<PostDetailDto>.Ok(new PostDetailDto(
            post.MaBaiDang,
            post.MaNguoiDung,
            post.NguoiDung?.HoTen ?? "Thành viên DONET",
            post.TieuDe,
            post.NoiDung,
            EnsureUtc(post.NgayDang),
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
                EnsureUtc(post.NgayDang),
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

        var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn && b.TrangThai, ct);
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
        var post = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == maBaiDang && !b.DaXoaAn && b.TrangThai, ct);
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
                $"{author.HoTen} vừa bình luận trong bài viết \"{Truncate(post.TieuDe, 80)}\".",
                $"/Student/Community/Details/{maBaiDang}");
        }

        return Tv4ServiceResult<CommentDto>.Ok(
            new CommentDto(comment.MaBinhLuan, comment.MaBaiDang, comment.MaNguoiDung, author.HoTen, comment.NoiDung, EnsureUtc(comment.NgayBinhLuan), true),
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

        var postLock = _postVoteLocks.GetOrAdd(maBaiDang, _ => new SemaphoreSlim(1, 1));
        await postLock.WaitAsync(ct);
        try
        {
            await using var tx = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(ct)
                : null;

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

            if (tx != null)
                await tx.CommitAsync(ct);

            return Tv4ServiceResult<VoteResultDto>.Ok(new VoteResultDto(maBaiDang, post.DiemVote, finalUserVote), "Đã cập nhật bình chọn.");
        }
        finally
        {
            postLock.Release();
        }
    }

    public async Task<Tv4ServiceResult<ReportDto>> CreateReportAsync(int maNguoiDung, CreateReportRequest request, CancellationToken ct = default)
    {
        var loai = (request.LoaiDoiTuong ?? string.Empty).Trim();
        var lyDo = (request.LyDo ?? string.Empty).Trim();
        if (loai is not ("BaiDang" or "BinhLuan" or "NguoiDung"))
            return Tv4ServiceResult<ReportDto>.Fail("Loại đối tượng báo cáo không hợp lệ (chỉ nhận BaiDang, BinhLuan hoặc NguoiDung).", 400);
        if (lyDo.Length < 5)
            return Tv4ServiceResult<ReportDto>.Fail("Vui lòng mô tả lý do báo cáo tối thiểu 5 ký tự.", 400);

        string? excerpt = null;
        int targetOwnerId = 0;

        if (loai == "BaiDang")
        {
            var post = await db.BaiDangs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.MaBaiDang == request.MaDoiTuong && !b.DaXoaAn && b.TrangThai, ct);
            if (post == null)
                return Tv4ServiceResult<ReportDto>.Fail("Bài viết được báo cáo không tồn tại hoặc đã bị ẩn.", 404);
            excerpt = post.TieuDe;
            targetOwnerId = post.MaNguoiDung;
        }
        else if (loai == "BinhLuan")
        {
            var comment = await db.BinhLuans.AsNoTracking()
                .FirstOrDefaultAsync(c => c.MaBinhLuan == request.MaDoiTuong && !c.DaXoaAn, ct);
            if (comment == null)
                return Tv4ServiceResult<ReportDto>.Fail("Bình luận được báo cáo không tồn tại hoặc đã bị ẩn.", 404);
            excerpt = Truncate(comment.NoiDung, 120);
            targetOwnerId = comment.MaNguoiDung;
        }
        else if (loai == "NguoiDung")
        {
            var targetUser = await db.NguoiDungs.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == request.MaDoiTuong, ct);
            if (targetUser == null)
                return Tv4ServiceResult<ReportDto>.Fail("Người dùng được báo cáo không tồn tại.", 404);
            if (targetUser.MaNguoiDung != maNguoiDung && await IsAdminUserAsync(targetUser.MaNguoiDung, targetUser.MaTaiKhoan, ct))
                return Tv4ServiceResult<ReportDto>.Fail("Không thể báo cáo tài khoản Quản trị viên.", 400);
            excerpt = targetUser.HoTen;
            targetOwnerId = targetUser.MaNguoiDung;
        }

        if (targetOwnerId == maNguoiDung)
            return Tv4ServiceResult<ReportDto>.Fail("Bạn không thể tự báo cáo nội dung hoặc tài khoản của chính mình.", 400);

        var existingStatuses = await db.BaoCaoViPhams.AsNoTracking()
            .Where(r => r.MaNguoiDungBaoCao == maNguoiDung &&
                        r.LoaiDoiTuong == loai &&
                        r.MaDoiTuong == request.MaDoiTuong &&
                        (r.TrangThai == TrangThaiBaoCao.ChoXuLy || r.TrangThai == TrangThaiBaoCao.DaXuLy))
            .Select(r => r.TrangThai)
            .ToListAsync(ct);

        if (existingStatuses.Contains(TrangThaiBaoCao.ChoXuLy))
            return Tv4ServiceResult<ReportDto>.Fail("Bạn đã gửi báo cáo cho nội dung này và đang chờ Admin xử lý.", 409);
        if (existingStatuses.Contains(TrangThaiBaoCao.DaXuLy))
            return Tv4ServiceResult<ReportDto>.Fail("Báo cáo của bạn đối với đối tượng này đã được xử lý trước đó.", 409);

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
            new ReportDto(report.MaBaoCao, reporterName, report.LoaiDoiTuong, report.MaDoiTuong, excerpt, report.LyDo, report.TrangThai.ToString(), report.GhiChuXuLy, EnsureUtc(report.NgayTao)),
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
        var userIds = reports.Where(r => r.LoaiDoiTuong == "NguoiDung").Select(r => r.MaDoiTuong).Distinct().ToList();

        var postTitles = postIds.Count == 0
            ? new Dictionary<int, string>()
            : await db.BaiDangs.AsNoTracking()
                .Where(b => postIds.Contains(b.MaBaiDang))
                .ToDictionaryAsync(b => b.MaBaiDang, b => b.TieuDe + (b.DaXoaAn ? " [Đã ẩn]" : ""), ct);

        var commentTexts = commentIds.Count == 0
            ? new Dictionary<int, string>()
            : await db.BinhLuans.AsNoTracking()
                .Where(c => commentIds.Contains(c.MaBinhLuan))
                .ToDictionaryAsync(c => c.MaBinhLuan, c => Truncate(c.NoiDung, 100) + (c.DaXoaAn ? " [Đã ẩn]" : ""), ct);

        var userNames = userIds.Count == 0
            ? new Dictionary<int, string>()
            : await db.NguoiDungs.AsNoTracking()
                .Include(n => n.TaiKhoan)
                .Where(n => userIds.Contains(n.MaNguoiDung))
                .ToDictionaryAsync(
                    n => n.MaNguoiDung,
                    n => n.HoTen + (n.TaiKhoan != null && !n.TaiKhoan.TrangThai ? " [Đã khóa]" : ""),
                    ct);

        return reports.Select(r =>
        {
            string? excerpt = r.LoaiDoiTuong switch
            {
                "BaiDang" => postTitles.GetValueOrDefault(r.MaDoiTuong, $"Bài đăng #{r.MaDoiTuong}"),
                "BinhLuan" => commentTexts.GetValueOrDefault(r.MaDoiTuong, $"Bình luận #{r.MaDoiTuong}"),
                "NguoiDung" => userNames.GetValueOrDefault(r.MaDoiTuong, $"Người dùng #{r.MaDoiTuong}"),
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
                EnsureUtc(r.NgayTao));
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
        if (report.LoaiDoiTuong is not ("BaiDang" or "BinhLuan" or "NguoiDung"))
            return Tv4ServiceResult<ReportDto>.Fail("Loại đối tượng báo cáo không hợp lệ.", 400);

        var note = string.IsNullOrWhiteSpace(request.GhiChuXuLy) ? null : request.GhiChuXuLy.Trim();
        string? excerpt = null;
        int? targetAuthorId = null;
        BaiDang? targetPost = null;
        BinhLuan? targetComment = null;
        NguoiDung? targetUser = null;

        if (report.LoaiDoiTuong == "BaiDang")
        {
            targetPost = await db.BaiDangs.FirstOrDefaultAsync(b => b.MaBaiDang == report.MaDoiTuong, ct);
            if (targetPost == null)
                return Tv4ServiceResult<ReportDto>.Fail("Bài viết bị báo cáo không tồn tại.", 404);

            excerpt = targetPost.TieuDe;
            targetAuthorId = targetPost.MaNguoiDung;
        }
        else if (report.LoaiDoiTuong == "BinhLuan")
        {
            targetComment = await db.BinhLuans.FirstOrDefaultAsync(c => c.MaBinhLuan == report.MaDoiTuong, ct);
            if (targetComment == null)
                return Tv4ServiceResult<ReportDto>.Fail("Bình luận bị báo cáo không tồn tại.", 404);

            excerpt = Truncate(targetComment.NoiDung, 100);
            targetAuthorId = targetComment.MaNguoiDung;
        }
        else if (report.LoaiDoiTuong == "NguoiDung")
        {
            targetUser = await db.NguoiDungs
                .Include(n => n.TaiKhoan)
                .Include(n => n.HoSoGiaoVien)
                .Include(n => n.HoSoHocSinh)
                .FirstOrDefaultAsync(n => n.MaNguoiDung == report.MaDoiTuong, ct);
            if (targetUser == null)
                return Tv4ServiceResult<ReportDto>.Fail("Người dùng bị báo cáo không tồn tại.", 404);

            excerpt = targetUser.HoTen + (targetUser.TaiKhoan != null && !targetUser.TaiKhoan.TrangThai ? " [Đã khóa]" : "");
            targetAuthorId = targetUser.MaNguoiDung;

            if (request.HideContent && await IsAdminUserAsync(targetUser.MaNguoiDung, targetUser.MaTaiKhoan, ct))
                return Tv4ServiceResult<ReportDto>.Fail("Không thể khóa tài khoản quản trị.", 400);
        }

        var affectedStudentRefunds = new List<(int StudentUserId, int MaDatLich, decimal GiaTien)>();
        var affectedTeacherCancellations = new List<(int TeacherUserId, int MaDatLich)>();
        var relatedPendingReports = new List<BaoCaoViPham>();

        var bookingIdsToLock = new SortedSet<int>();
        if (request.HideContent && targetUser != null)
        {
            var nowForLockLookup = DateTime.UtcNow;
            if (targetUser.HoSoGiaoVien != null)
            {
                var teacherProfileId = targetUser.HoSoGiaoVien.MaHoSoGiaoVien;
                var teacherBookingIds = await db.DatLichs.AsNoTracking()
                    .Where(d => d.LichRanhGiaoVien != null
                                && d.LichRanhGiaoVien.MaHoSoGiaoVien == teacherProfileId
                                && (d.TrangThai == TrangThaiDatLich.DaDat || d.TrangThai == TrangThaiDatLich.DangDienRa)
                                && (d.PhienHoc1V1 == null || !d.PhienHoc1V1.DaHoanThanhNghiemThu))
                    .Select(d => d.MaDatLich)
                    .ToListAsync(ct);
                foreach (var id in teacherBookingIds) bookingIdsToLock.Add(id);
            }

            if (targetUser.HoSoHocSinh != null)
            {
                var studentProfileId = targetUser.HoSoHocSinh.MaHoSoHocSinh;
                var studentBookingIds = await db.DatLichs.AsNoTracking()
                    .Where(d => d.MaHoSoHocSinh == studentProfileId
                                && d.TrangThai == TrangThaiDatLich.DaDat
                                && d.LichRanhGiaoVien != null
                                && d.LichRanhGiaoVien.ThoiGianBatDau > nowForLockLookup
                                && (d.PhienHoc1V1 == null || !d.PhienHoc1V1.DaHoanThanhNghiemThu))
                    .Select(d => d.MaDatLich)
                    .ToListAsync(ct);
                foreach (var id in studentBookingIds) bookingIdsToLock.Add(id);
            }
        }

        var acquiredBookingLocks = new List<SemaphoreSlim>(bookingIdsToLock.Count);
        try
        {
            foreach (var bookingId in bookingIdsToLock)
            {
                var bookingLock = TutoringConcurrencyLocks.GetBookingLock(bookingId);
                await bookingLock.WaitAsync(ct);
                acquiredBookingLocks.Add(bookingLock);
            }

            await using var tx = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(ct)
                : null;

            try
            {
                if (request.HideContent)
                {
                    if (targetPost != null)
                    {
                        targetPost.DaXoaAn = true;
                        targetPost.TrangThai = false;
                    }
                    else if (targetComment != null)
                    {
                        targetComment.DaXoaAn = true;
                    }
                    else if (targetUser != null)
                    {
                        var now = DateTime.UtcNow;
                        var lockReason = note ?? $"Vi phạm cộng đồng: {report.LyDo}";
                        var truncatedLockReason = lockReason.Length <= 500 ? lockReason : lockReason[..500];

                        if (targetUser.HoSoGiaoVien != null)
                        {
                            var teacherProfileId = targetUser.HoSoGiaoVien.MaHoSoGiaoVien;
                            var cancelReason = $"Giáo viên bị khóa tài khoản: {truncatedLockReason}";
                            var truncatedCancelReason = cancelReason.Length <= 500 ? cancelReason : cancelReason[..500];

                            var activeBookings = await db.DatLichs
                                .Include(d => d.LichRanhGiaoVien)
                                .Include(d => d.HoSoHocSinh)
                                .Include(d => d.PhienHoc1V1)
                                .Include(d => d.KhoanTamGiu)
                                .Include(d => d.YeuCauHuyBuoi)
                                .Where(d => d.LichRanhGiaoVien != null
                                            && d.LichRanhGiaoVien.MaHoSoGiaoVien == teacherProfileId
                                            && (d.TrangThai == TrangThaiDatLich.DaDat || d.TrangThai == TrangThaiDatLich.DangDienRa)
                                            && (d.PhienHoc1V1 == null || !d.PhienHoc1V1.DaHoanThanhNghiemThu))
                                .ToListAsync(ct);

                            foreach (var booking in activeBookings)
                            {
                                var slot = booking.LichRanhGiaoVien;
                                var session = booking.PhienHoc1V1;

                                // Không tự động thu hồi 100% đối với buổi DangDienRa đã dạy xong qua ThoiGianKetThuc mà cả 2 bên đều đã điểm danh
                                if (booking.TrangThai == TrangThaiDatLich.DangDienRa &&
                                    slot != null &&
                                    EnsureUtc(slot.ThoiGianKetThuc) <= now &&
                                    session?.GioVaoGiaoVien != null &&
                                    session?.GioVaoHocSinh != null)
                                {
                                    continue;
                                }

                                var cancelResult = await CancelAndRefundBookingForBanAsync(
                                    booking,
                                    adminUserId,
                                    now,
                                    truncatedCancelReason,
                                    cancelId => $"Hoàn tiền 100% do giáo viên bị khóa tài khoản [DatLich:#{booking.MaDatLich}][YeuCauHuy:#{cancelId}]",
                                    tx,
                                    ct);

                                if (!cancelResult.Success)
                                    return cancelResult.ErrorResult!;

                                if (cancelResult.Refunded && booking.HoSoHocSinh != null && booking.HoSoHocSinh.MaNguoiDung > 0)
                                    affectedStudentRefunds.Add((booking.HoSoHocSinh.MaNguoiDung, booking.MaDatLich, booking.GiaTien));
                            }

                            var openSlots = await db.LichRanhGiaoViens
                                .Where(s => s.MaHoSoGiaoVien == teacherProfileId && s.TrangThai == TrangThaiLichRanh.Trong)
                                .ToListAsync(ct);
                            foreach (var slot in openSlots)
                            {
                                slot.TrangThai = TrangThaiLichRanh.DaHuy;
                                if (!db.Database.IsRelational())
                                    slot.RowVersion = Guid.NewGuid().ToByteArray();
                            }
                        }

                        if (targetUser.HoSoHocSinh != null)
                        {
                            var studentProfileId = targetUser.HoSoHocSinh.MaHoSoHocSinh;
                            const string studentCancelReason = "Tài khoản học sinh bị khóa do vi phạm cộng đồng.";

                            var studentBookings = await db.DatLichs
                                .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien)
                                .Include(d => d.PhienHoc1V1)
                                .Include(d => d.KhoanTamGiu)
                                .Include(d => d.YeuCauHuyBuoi)
                                .Where(d => d.MaHoSoHocSinh == studentProfileId
                                            && d.TrangThai == TrangThaiDatLich.DaDat
                                            && d.LichRanhGiaoVien != null
                                            && d.LichRanhGiaoVien.ThoiGianBatDau > now
                                            && (d.PhienHoc1V1 == null || !d.PhienHoc1V1.DaHoanThanhNghiemThu))
                                .ToListAsync(ct);

                            foreach (var booking in studentBookings)
                            {
                                var slot = booking.LichRanhGiaoVien;
                                var session = booking.PhienHoc1V1;
                                if (booking.TrangThai != TrangThaiDatLich.DaDat ||
                                    slot == null ||
                                    EnsureUtc(slot.ThoiGianBatDau) <= now ||
                                    session?.DaHoanThanhNghiemThu == true)
                                {
                                    continue;
                                }

                                var cancelResult = await CancelAndRefundBookingForBanAsync(
                                    booking,
                                    adminUserId,
                                    now,
                                    studentCancelReason,
                                    cancelId => $"Hoàn tiền do tài khoản học sinh bị khóa [DatLich:#{booking.MaDatLich}][YeuCauHuy:#{cancelId}]",
                                    tx,
                                    ct);

                                if (!cancelResult.Success)
                                    return cancelResult.ErrorResult!;

                                var teacherUserId = slot.HoSoGiaoVien?.MaNguoiDung ?? 0;
                                if (teacherUserId > 0)
                                    affectedTeacherCancellations.Add((teacherUserId, booking.MaDatLich));
                            }
                        }

                        if (targetUser.TaiKhoan != null)
                        {
                            targetUser.TaiKhoan.TrangThai = false;
                            targetUser.TaiKhoan.LyDoKhoa = truncatedLockReason;
                        }

                        var identityUser = await db.Users.FirstOrDefaultAsync(u => u.MaNguoiDung == targetUser.MaNguoiDung, ct);
                        if (identityUser != null)
                            identityUser.SecurityStamp = Guid.NewGuid().ToString();

                        excerpt = $"{targetUser.HoTen} [Đã khóa]";
                    }

                    relatedPendingReports = await db.BaoCaoViPhams
                        .Where(r => r.MaBaoCao != report.MaBaoCao
                                    && r.LoaiDoiTuong == report.LoaiDoiTuong
                                    && r.MaDoiTuong == report.MaDoiTuong
                                    && r.TrangThai == TrangThaiBaoCao.ChoXuLy)
                        .ToListAsync(ct);

                    var syncNote = $"Đã xử lý đồng bộ theo báo cáo #{report.MaBaoCao}";
                    foreach (var related in relatedPendingReports)
                    {
                        related.TrangThai = TrangThaiBaoCao.DaXuLy;
                        related.DaXuLy = true;
                        related.AdminXuLy = adminUserId;
                        related.GhiChuXuLy = syncNote;
                    }
                }

                report.TrangThai = request.HideContent ? TrangThaiBaoCao.DaXuLy : TrangThaiBaoCao.TuChoi;
                report.DaXuLy = true;
                report.AdminXuLy = adminUserId;
                report.GhiChuXuLy = note;

                await db.SaveChangesAsync(ct);
                if (tx != null) await tx.CommitAsync(ct);
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync(ct);
                logger.LogError(ex, "Lỗi xử lý báo cáo vi phạm #{ReportId}", maBaoCao);
                return Tv4ServiceResult<ReportDto>.Fail("Không thể xử lý báo cáo vi phạm lúc này.", 500);
            }
        }
        finally
        {
            for (var i = acquiredBookingLocks.Count - 1; i >= 0; i--)
                acquiredBookingLocks[i].Release();
        }

        var targetLink = report.LoaiDoiTuong == "BaiDang" && !request.HideContent
            ? $"/Student/Community/Details/{report.MaDoiTuong}"
            : "/Student/Community";

        foreach (var item in affectedStudentRefunds)
        {
            await SafeNotifyAsync(
                item.StudentUserId,
                "Lịch học 1-1 đã được hủy và hoàn tiền 100%",
                $"Lịch #{item.MaDatLich} đã bị hủy do tài khoản giáo viên bị khóa vì vi phạm. Số tiền {item.GiaTien:N0}đ đã được hoàn về ví của bạn.",
                "/Student/Tutors?tab=bookings");
        }

        foreach (var item in affectedTeacherCancellations)
        {
            await SafeNotifyAsync(
                item.TeacherUserId,
                "Buổi dạy 1-1 đã bị hủy",
                $"Buổi dạy 1-1 #{item.MaDatLich} đã bị hủy do tài khoản học sinh bị khóa vi phạm. Bạn có thể mở lại khung giờ rảnh mới nếu cần.",
                "/Teacher/Schedule");
        }

        if (request.HideContent && targetAuthorId.HasValue && targetAuthorId.Value > 0)
        {
            var notifyTitle = report.LoaiDoiTuong == "NguoiDung"
                ? "Tài khoản của bạn đã bị khóa do vi phạm cộng đồng"
                : "Nội dung cộng đồng đã bị ẩn do vi phạm";
            var notifyBody = report.LoaiDoiTuong == "NguoiDung"
                ? $"Tài khoản của bạn đã bị khóa bởi Tổ kiểm duyệt. Lý do: {report.GhiChuXuLy ?? report.LyDo}"
                : $"Nội dung ({report.LoaiDoiTuong} #{report.MaDoiTuong}) của bạn đã bị Tổ kiểm duyệt ẩn. Lý do: {report.GhiChuXuLy ?? report.LyDo}";

            await SafeNotifyAsync(targetAuthorId.Value, notifyTitle, notifyBody, targetLink);
        }

        await SafeNotifyAsync(report.MaNguoiDungBaoCao,
            "Kết quả xử lý báo cáo vi phạm",
            request.HideContent
                ? $"Báo cáo #{report.MaBaoCao} của bạn đã được xác nhận và xử lý vi phạm. Cảm ơn bạn đã góp phần xây dựng cộng đồng DONET!"
                : $"Báo cáo #{report.MaBaoCao} của bạn đã được xem xét nhưng chưa đủ cơ sở vi phạm.",
            targetLink);

        foreach (var related in relatedPendingReports)
        {
            await SafeNotifyAsync(related.MaNguoiDungBaoCao,
                "Kết quả xử lý báo cáo vi phạm",
                $"Báo cáo #{related.MaBaoCao} của bạn đã được xác nhận và xử lý vi phạm. Cảm ơn bạn đã góp phần xây dựng cộng đồng DONET!",
                targetLink);
        }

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
                EnsureUtc(report.NgayTao)),
            request.HideContent
                ? (report.LoaiDoiTuong == "NguoiDung" ? "Đã khóa tài khoản vi phạm và hoàn tất báo cáo." : "Đã ẩn nội dung vi phạm và hoàn tất báo cáo.")
                : "Đã bỏ qua báo cáo.");
    }

    private async Task<(bool Success, bool Refunded, Tv4ServiceResult<ReportDto>? ErrorResult)> CancelAndRefundBookingForBanAsync(
        DatLich booking,
        int adminUserId,
        DateTime now,
        string cancelReason,
        Func<int, string> buildRefundDescription,
        IDbContextTransaction? tx,
        CancellationToken ct)
    {
        var existingCancel = booking.YeuCauHuyBuoi;
        var prevCancelUser = existingCancel?.MaNguoiDungHuy ?? 0;
        var prevCancelTime = existingCancel?.ThoiGianHuy ?? now;
        var prevCancelReason = existingCancel?.LyDoHuy;
        var prevRefundAmount = existingCancel?.SoTienDuocHoan ?? 0;
        var prevDungHan = existingCancel?.DungHan ?? false;
        var prevTrangThai = existingCancel?.TrangThai ?? TrangThaiYeuCauHuy.TuChoi;
        var prevNguoiDuyet = existingCancel?.NguoiDuyet;
        var prevDaDuyet = existingCancel?.DaDuyet ?? false;

        YeuCauHuyBuoi yc;
        if (existingCancel == null)
        {
            yc = new YeuCauHuyBuoi
            {
                MaDatLich = booking.MaDatLich,
                MaNguoiDungHuy = adminUserId,
                ThoiGianHuy = now,
                LyDoHuy = cancelReason,
                DungHan = true,
                SoTienDuocHoan = booking.GiaTien,
                TrangThai = TrangThaiYeuCauHuy.DaDuyet,
                DaDuyet = true,
                NguoiDuyet = adminUserId
            };
            db.YeuCauHuyBuois.Add(yc);
        }
        else
        {
            yc = existingCancel;
            yc.MaNguoiDungHuy = adminUserId;
            yc.ThoiGianHuy = now;
            yc.LyDoHuy = cancelReason;
            yc.DungHan = true;
            yc.SoTienDuocHoan = booking.GiaTien;
            yc.TrangThai = TrangThaiYeuCauHuy.DaDuyet;
            yc.DaDuyet = true;
            yc.NguoiDuyet = adminUserId;
        }

        await db.SaveChangesAsync(ct);

        bool refunded = false;
        if (booking.KhoanTamGiu != null && !booking.KhoanTamGiu.DaGiaiPhong)
        {
            var refundRes = await walletService.HoanTienHuyLichAsync(
                yc.MaYeuCauHuy,
                booking.MaDatLich,
                booking.GiaTien,
                ct,
                buildRefundDescription(yc.MaYeuCauHuy));

            if (!refundRes.Success)
            {
                if (tx != null)
                {
                    await tx.RollbackAsync(ct);
                }
                else
                {
                    if (existingCancel == null)
                    {
                        db.YeuCauHuyBuois.Remove(yc);
                    }
                    else
                    {
                        yc.MaNguoiDungHuy = prevCancelUser;
                        yc.ThoiGianHuy = prevCancelTime;
                        yc.LyDoHuy = prevCancelReason;
                        yc.SoTienDuocHoan = prevRefundAmount;
                        yc.DungHan = prevDungHan;
                        yc.TrangThai = prevTrangThai;
                        yc.NguoiDuyet = prevNguoiDuyet;
                        yc.DaDuyet = prevDaDuyet;
                    }
                    await db.SaveChangesAsync(ct);
                }

                return (false, false, Tv4ServiceResult<ReportDto>.Fail(
                    $"Không thể hoàn tiền cho lịch học #{booking.MaDatLich}: {refundRes.Message}",
                    409));
            }

            if (!await db.HoanTiens.AnyAsync(h => h.MaYeuCauHuy == yc.MaYeuCauHuy, ct))
            {
                db.HoanTiens.Add(new HoanTien
                {
                    MaYeuCauHuy = yc.MaYeuCauHuy,
                    MaGiaoDichVi = refundRes.TransactionId,
                    SoTienHoan = booking.GiaTien,
                    NgayHoanTien = now,
                    TrangThai = true
                });
            }

            refunded = true;
        }

        booking.TrangThai = TrangThaiDatLich.DaHuy;
        booking.NguoiHuy = adminUserId;
        if (booking.LichRanhGiaoVien != null)
        {
            booking.LichRanhGiaoVien.TrangThai = TrangThaiLichRanh.DaHuy;
            if (!db.Database.IsRelational())
                booking.LichRanhGiaoVien.RowVersion = Guid.NewGuid().ToByteArray();
        }
        if (booking.PhienHoc1V1 != null)
            booking.PhienHoc1V1.TrangThai = TrangThaiPhienHoc.VangMat;

        return (true, refunded, null);
    }
}
