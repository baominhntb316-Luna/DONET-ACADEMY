using System.Collections.Concurrent;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// TV2 — Module 3.4: Khóa học tri thức (Khóa → Chương → Bài), mua khóa học, quyền vào học & tiến độ.
/// Quy tắc:
///  • Mua: chốt giá tại thời điểm mua (DangKyKhoaHoc.SoTienThanhToan), không mua trùng, khóa 0đ không gọi ví.
///    Ghi đăng ký + trừ ví (TV5) trong CÙNG transaction → hoặc cả hai thành công, hoặc không có gì.
///  • Xem bài: chỉ khi bài "Học thử" (MienPhiXemTruoc) hoặc đã mua. Backend luôn kiểm tra, không tin giao diện.
///  • Tiến độ: chỉ ghi cho học sinh đã mua khóa học; % = bài đã hoàn thành / tổng số bài hiện tại của khóa.
///  • Khóa ngừng phát hành (DaPhatHanh = false): ẩn với người chưa mua, người đã mua vẫn học tiếp.
/// </summary>
public sealed class CourseService(
    ApplicationDbContext db,
    IWalletService walletService,
    INotificationService notificationService,
    MissionProgressService missions,
    ILogger<CourseService> logger,
    Tv2CourseOptions courseOptions) : ICourseService
{
    private async Task SafeNotifyAsync(int maNguoiDung, string tieuDe, string noiDung)
    {
        try { await notificationService.TaoThongBaoAsync(maNguoiDung, tieuDe, noiDung); }
        catch (Exception ex) { logger.LogWarning(ex, "Không thể gửi thông báo tới người dùng #{UserId}", maNguoiDung); }
    }

    private Task<bool> IsEnrolledAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct) =>
        db.DangKyKhoaHocs.AnyAsync(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == maKhoaHoc && d.TrangThai, ct);

    /// <summary>
    /// Bài đã hoàn thành của học sinh kèm mã khóa học. Dùng JOIN tường minh thay vì đi qua navigation 2 tầng
    /// (t.BaiHoc.ChuongHoc.MaKhoaHoc) vì In-Memory provider lỗi "Nullable object must have a value" với cách đó.
    /// Lọc khóa học nằm TRONG câu JOIN và chỉ trả cột thô (anonymous type): SQL Server không dịch được
    /// điều kiện lọc đặt sau một projection dạng constructor (record), còn In-Memory thì chạy được — từng gây lỗi 500
    /// ở trang chi tiết/học bài khi chạy SQL Server.
    /// </summary>
    private IQueryable<CompletedLessonRow> CompletedLessons(int maHoSoHocSinh, int? maKhoaHoc = null) =>
        from t in db.TienDoBaiHocs.AsNoTracking()
        join b in db.BaiHocs.AsNoTracking() on t.MaBaiHoc equals b.MaBaiHoc
        join c in db.ChuongHocs.AsNoTracking() on b.MaChuongHoc equals c.MaChuongHoc
        where t.MaHoSoHocSinh == maHoSoHocSinh && t.DaHoanThanh
              && (maKhoaHoc == null || c.MaKhoaHoc == maKhoaHoc)
        select new CompletedLessonRow { MaKhoaHoc = c.MaKhoaHoc, MaBaiHoc = t.MaBaiHoc };

    // Member-init (không dùng constructor) để EF Core vẫn ghép được Select/Count phía sau trên mọi provider.
    private sealed class CompletedLessonRow
    {
        public int MaKhoaHoc { get; init; }
        public int MaBaiHoc { get; init; }
    }

    private async Task<(int Done, int Total)> CountProgressAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct)
    {
        var total = await (from b in db.BaiHocs
                           join c in db.ChuongHocs on b.MaChuongHoc equals c.MaChuongHoc
                           where c.MaKhoaHoc == maKhoaHoc
                           select b.MaBaiHoc).CountAsync(ct);
        var done = await CompletedLessons(maHoSoHocSinh, maKhoaHoc).CountAsync(ct);
        return (done, total);
    }

    private async Task<HashSet<int>> CompletedLessonIdsAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct) =>
        (await CompletedLessons(maHoSoHocSinh, maKhoaHoc)
            .Select(x => x.MaBaiHoc)
            .ToListAsync(ct)).ToHashSet();

    private Task<KhoaHocTriThuc?> LoadCourseTreeAsync(int maKhoaHoc, CancellationToken ct) =>
        db.KhoaHocTriThucs.AsNoTracking()
            .Include(k => k.MonHoc)
            .Include(k => k.KhoiLop)
            .Include(k => k.ChuongHocs).ThenInclude(c => c.BaiHocs)
            .FirstOrDefaultAsync(k => k.MaKhoaHoc == maKhoaHoc, ct);

    /// <summary>Khóa đang mở bán cho người chưa sở hữu: đã phát hành và môn học chưa bị Admin ẩn.</summary>
    private static bool DangMoBan(KhoaHocTriThuc course) => course.DaPhatHanh && course.MonHoc?.TrangThai != false;

    private static List<ChapterDto> BuildOutline(KhoaHocTriThuc course, bool enrolled, HashSet<int> completed) =>
        course.ChuongHocs
            .OrderBy(c => c.ThuTu).ThenBy(c => c.MaChuongHoc)
            .Select(c => new ChapterDto(
                c.MaChuongHoc,
                c.TenChuong,
                c.ThuTu,
                c.BaiHocs
                    .OrderBy(b => b.ThuTu).ThenBy(b => b.MaBaiHoc)
                    .Select(b => new LessonOutlineDto(
                        b.MaBaiHoc, b.TieuDe, b.ThoiLuongPhut, b.ThuTu, b.MienPhiXemTruoc,
                        enrolled || b.MienPhiXemTruoc,
                        completed.Contains(b.MaBaiHoc)))
                    .ToList()))
            .ToList();

    public async Task<CourseCatalogDto> GetCatalogAsync(int maHoSoHocSinh, int? maMonHoc, int? maKhoiLop, bool chiKhoaCuaToi, bool chiYeuThich = false, int? maToHop = null, string? tuKhoa = null, string? sapXep = null, CancellationToken ct = default)
    {
        // Tổ hợp học sinh đã chọn (tổ hợp chính lên đầu) → gợi ý & lọc khóa học theo môn trong tổ hợp.
        var toHopRows = await db.HocSinh_ToHops.AsNoTracking()
            // Không lọc TrangThai: tổ hợp mặc định Admin đã ẩn vẫn thuộc về học sinh đã chọn (giống trang Tổ hợp môn).
            .Where(x => x.MaHoSoHocSinh == maHoSoHocSinh)
            .OrderByDescending(x => x.LaToHopChinh).ThenBy(x => x.NgayChon)
            .Select(x => new
            {
                x.MaToHopMon,
                x.ToHopMon!.TenToHop,
                x.LaToHopChinh,
                Mons = x.ToHopMon.ToHop_MonHocs.OrderBy(m => m.ThuTu)
                    .Select(m => new SubjectDto(m.MaMonHoc, m.MonHoc!.TenMonHoc, m.MonHoc.NhomMon, m.MonHoc.IconName)).ToList()
            })
            .ToListAsync(ct);
        var toHopCuaToi = toHopRows.Select(t => new CatalogCombinationDto(t.MaToHopMon, t.TenToHop, t.LaToHopChinh, t.Mons)).ToList();
        // Chỉ lọc theo tổ hợp học sinh đã chọn; mã lạ bị bỏ qua (không lộ tổ hợp tự tạo của người khác).
        var toHopLoc = maToHop.HasValue ? toHopCuaToi.FirstOrDefault(t => t.MaToHopMon == maToHop.Value) : null;
        var monTrongToHop = toHopLoc?.MonHocs.Select(m => m.MaMonHoc).ToList();

        var subjects = await db.MonHocs.AsNoTracking()
            .Where(m => m.TrangThai)
            .OrderBy(m => m.NhomMon).ThenBy(m => m.TenMonHoc)
            .Select(m => new SubjectDto(m.MaMonHoc, m.TenMonHoc, m.NhomMon, m.IconName))
            .ToListAsync(ct);
        var grades = await db.KhoiLops.AsNoTracking()
            .OrderBy(k => k.ThuTu)
            .Select(k => new LookupDto(k.MaKhoiLop, k.TenKhoi))
            .ToListAsync(ct);
        // Mã môn/khối không có trong danh sách (id lạ, môn đã ẩn) → bỏ qua bộ lọc đó, để kết quả khớp với nút "Tất cả" đang sáng.
        if (maMonHoc.HasValue && subjects.All(m => m.MaMonHoc != maMonHoc.Value)) maMonHoc = null;
        if (maKhoiLop.HasValue && grades.All(k => k.Id != maKhoiLop.Value)) maKhoiLop = null;

        var myCourseIds = await db.DangKyKhoaHocs.AsNoTracking()
            .Where(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.TrangThai)
            .Select(d => d.MaKhoaHoc)
            .ToListAsync(ct);

        var favoriteCourseIds = (await db.KhoaHocYeuThichs.AsNoTracking()
            .Where(f => f.MaHoSoHocSinh == maHoSoHocSinh)
            .Select(f => f.MaKhoaHoc)
            .ToListAsync(ct)).ToHashSet();

        // Khóa chưa có bài nào (đang biên soạn) hoặc thuộc môn Admin đã ẩn không hiện cho người chưa sở hữu.
        var query = db.KhoaHocTriThucs.AsNoTracking()
            .Where(k => myCourseIds.Contains(k.MaKhoaHoc) ||
                        (k.DaPhatHanh && k.MonHoc != null && k.MonHoc.TrangThai && k.ChuongHocs.Any(c => c.BaiHocs.Any())));
        if (maMonHoc.HasValue) query = query.Where(k => k.MaMonHoc == maMonHoc.Value);
        if (maKhoiLop.HasValue) query = query.Where(k => k.MaKhoiLop == maKhoiLop.Value || k.MaKhoiLop == null);
        if (chiKhoaCuaToi) query = query.Where(k => myCourseIds.Contains(k.MaKhoaHoc));
        if (chiYeuThich) query = query.Where(k => favoriteCourseIds.Contains(k.MaKhoaHoc));
        if (monTrongToHop != null) query = query.Where(k => monTrongToHop.Contains(k.MaMonHoc));

        // Tìm theo tên khóa học hoặc tên môn. Không tìm trong mô tả: "Hóa" sẽ khớp nhầm chữ "Khóa" có ở hầu hết mô tả.
        var tu = tuKhoa?.Trim();
        if (tu is { Length: > Tv2Rules.DoDaiTuKhoaTimKhoaHocToiDa }) tu = tu[..Tv2Rules.DoDaiTuKhoaTimKhoaHocToiDa];
        // Không phân biệt hoa/thường (PostgreSQL phân biệt, SQL Server thì không → ToLower() chạy đúng trên cả hai và In-Memory)
        // và chỉ khớp từ ĐẦU MỘT TỪ: thêm khoảng trắng phía trước cả tên lẫn từ khóa, coi - ( · / : là ranh giới từ.
        // Nếu khớp giữa từ thì "hóa" sẽ khớp nhầm chữ "Khóa" có ở đầu nhiều tên khóa học.
        // Nhiều từ ("ôn tập toán"): MỖI từ phải khớp đầu một từ trong tên khóa hoặc tên môn (không bắt buộc liền nhau),
        // nên "ôn tập toán" tìm ra "Ôn tập theo chuyên đề · Toán học". Gõ nhiều dấu cách liền nhau cũng không ảnh hưởng.
        if (!string.IsNullOrEmpty(tu))
        {
            foreach (var tuDon in tu.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Distinct().Take(8))
            {
                var tuThuong = " " + tuDon;
                query = query.Where(k =>
                    (" " + k.TenKhoaHoc.ToLower().Replace("-", " ").Replace("(", " ").Replace("·", " ").Replace("/", " ").Replace(":", " ")).Contains(tuThuong)
                    || (k.MonHoc != null && (" " + k.MonHoc.TenMonHoc.ToLower()).Contains(tuThuong)));
            }
        }

        // Sắp xếp: mặc định mới nhất; giá tăng/giảm; tên A–Z. Giá trị lạ → mới nhất.
        var sx = sapXep is "gia-tang" or "gia-giam" or "ten" ? sapXep : null;
        query = sx switch
        {
            "gia-tang" => query.OrderBy(k => k.GiaTien).ThenByDescending(k => k.NgayTao).ThenBy(k => k.MaKhoaHoc),
            "gia-giam" => query.OrderByDescending(k => k.GiaTien).ThenByDescending(k => k.NgayTao).ThenBy(k => k.MaKhoaHoc),
            "ten" => query.OrderBy(k => k.TenKhoaHoc).ThenBy(k => k.MaKhoaHoc),
            _ => query.OrderByDescending(k => k.NgayTao).ThenBy(k => k.MaKhoaHoc)
        };

        var rows = await query
            .Select(k => new
            {
                k.MaKhoaHoc, k.TenKhoaHoc, k.MoTa, k.MaMonHoc,
                TenMon = k.MonHoc != null ? k.MonHoc.TenMonHoc : "",
                k.MaKhoiLop,
                TenKhoi = k.KhoiLop != null ? k.KhoiLop.TenKhoi : null,
                k.GiaTien, k.HinhAnh,
                SoChuong = k.ChuongHocs.Count,
                SoBai = k.ChuongHocs.SelectMany(c => c.BaiHocs).Count(),
                TongPhut = k.ChuongHocs.SelectMany(c => c.BaiHocs).Sum(b => (int?)b.ThoiLuongPhut) ?? 0
            })
            .ToListAsync(ct);

        // Lấy danh sách rồi đếm trong bộ nhớ (số bài của 1 học sinh nhỏ) — tránh GroupBy qua navigation trên In-Memory.
        var doneByCourse = (await CompletedLessons(maHoSoHocSinh).Select(x => x.MaKhoaHoc).ToListAsync(ct))
            .GroupBy(x => x)
            .ToDictionary(g => g.Key, g => g.Count());

        var items = rows.Select(r =>
        {
            var enrolled = myCourseIds.Contains(r.MaKhoaHoc);
            var pct = enrolled ? Tv2Shared.Percent(doneByCourse.GetValueOrDefault(r.MaKhoaHoc), r.SoBai) : 0;
            return new CourseListItemDto(r.MaKhoaHoc, r.TenKhoaHoc, r.MoTa, r.MaMonHoc, r.TenMon, r.MaKhoiLop, r.TenKhoi,
                r.GiaTien, r.HinhAnh, r.SoChuong, r.SoBai, r.TongPhut, enrolled, pct, favoriteCourseIds.Contains(r.MaKhoaHoc));
        }).ToList();

        var myGrade = await db.HoSoHocSinhs.AsNoTracking()
            .Where(h => h.MaHoSoHocSinh == maHoSoHocSinh)
            .Select(h => h.MaKhoiLop)
            .FirstOrDefaultAsync(ct);

        return new CourseCatalogDto(items, subjects, grades, myGrade, maMonHoc, maKhoiLop, chiKhoaCuaToi, chiYeuThich,
            toHopCuaToi, toHopLoc?.MaToHopMon, string.IsNullOrEmpty(tu) ? null : tu, sx);
    }

    public async Task<Tv2ServiceResult<CourseDetailDto>> GetDetailAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct = default)
    {
        var course = await LoadCourseTreeAsync(maKhoaHoc, ct);
        if (course == null) return Tv2ServiceResult<CourseDetailDto>.Fail("Không tìm thấy khóa học.", 404);

        var enrollment = await db.DangKyKhoaHocs.AsNoTracking()
            .FirstOrDefaultAsync(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == maKhoaHoc && d.TrangThai, ct);
        var enrolled = enrollment != null;
        if (!DangMoBan(course) && !enrolled)
            return Tv2ServiceResult<CourseDetailDto>.Fail("Khóa học đã ngừng phát hành.", 404);

        var completed = enrolled ? await CompletedLessonIdsAsync(maHoSoHocSinh, maKhoaHoc, ct) : new HashSet<int>();
        var outline = BuildOutline(course, enrolled, completed);
        var total = outline.Sum(c => c.BaiHocs.Count);
        var done = outline.Sum(c => c.BaiHocs.Count(b => b.DaHoanThanh));

        var isFavorite = await db.KhoaHocYeuThichs.AsNoTracking()
            .AnyAsync(f => f.MaHoSoHocSinh == maHoSoHocSinh && f.MaKhoaHoc == maKhoaHoc, ct);

        return Tv2ServiceResult<CourseDetailDto>.Ok(new CourseDetailDto(
            course.MaKhoaHoc,
            course.TenKhoaHoc,
            course.MoTa,
            course.MonHoc?.TenMonHoc ?? "",
            course.KhoiLop?.TenKhoi,
            course.GiaTien,
            course.HinhAnh,
            course.DaPhatHanh,
            enrolled,
            enrollment?.SoTienThanhToan,
            done,
            total,
            Tv2Shared.Percent(done, total),
            course.ChuongHocs.SelectMany(c => c.BaiHocs).Sum(b => b.ThoiLuongPhut),
            outline,
            isFavorite));
    }

    public async Task<Tv2ServiceResult<CourseFavoriteResultDto>> ToggleFavoriteAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct = default)
    {
        var existing = await db.KhoaHocYeuThichs
            .FirstOrDefaultAsync(f => f.MaHoSoHocSinh == maHoSoHocSinh && f.MaKhoaHoc == maKhoaHoc, ct);

        // Chỉ được thêm yêu thích khóa mà học sinh nhìn thấy trong kho (cùng điều kiện với GetCatalogAsync):
        // khóa đã sở hữu, hoặc đã phát hành và có bài học. Bỏ yêu thích thì luôn cho phép.
        if (existing == null)
        {
            var thayDuoc = await db.KhoaHocTriThucs.AsNoTracking().AnyAsync(k => k.MaKhoaHoc == maKhoaHoc &&
                (db.DangKyKhoaHocs.Any(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == k.MaKhoaHoc && d.TrangThai)
                 || (k.DaPhatHanh && k.MonHoc != null && k.MonHoc.TrangThai && k.ChuongHocs.Any(c => c.BaiHocs.Any()))), ct);
            if (!thayDuoc)
                return Tv2ServiceResult<CourseFavoriteResultDto>.Fail("Không tìm thấy khóa học.", 404);
        }

        bool nowFavorite;
        if (existing != null)
        {
            db.KhoaHocYeuThichs.Remove(existing);
            nowFavorite = false;
        }
        else
        {
            db.KhoaHocYeuThichs.Add(new KhoaHocYeuThich
            {
                MaHoSoHocSinh = maHoSoHocSinh,
                MaKhoaHoc = maKhoaHoc,
                NgayLuu = DateTime.UtcNow
            });
            nowFavorite = true;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Bấm đúp / 2 tab: request kia vừa thêm (trùng khóa chính) hoặc vừa xóa (0 dòng bị ảnh hưởng) trước.
            // Không báo lỗi 500 — trả về trạng thái thực tế đang lưu trong DB.
            logger.LogInformation(ex, "Yêu thích khóa #{KhoaHoc} của HS #{HocSinh} vừa bị request khác cập nhật", maKhoaHoc, maHoSoHocSinh);
            db.ChangeTracker.Clear();
            nowFavorite = await db.KhoaHocYeuThichs.AsNoTracking()
                .AnyAsync(f => f.MaHoSoHocSinh == maHoSoHocSinh && f.MaKhoaHoc == maKhoaHoc, ct);
        }

        return Tv2ServiceResult<CourseFavoriteResultDto>.Ok(
            new CourseFavoriteResultDto(maKhoaHoc, nowFavorite),
            nowFavorite ? "Đã lưu khóa học vào danh sách yêu thích." : "Đã bỏ lưu khỏi danh sách yêu thích.");
    }

    public async Task<Tv2ServiceResult<PurchaseCourseResultDto>> PurchaseAsync(int maHoSoHocSinh, int maKhoaHoc, decimal? giaMongDoi = null, CancellationToken ct = default)
    {
        var course = await db.KhoaHocTriThucs.AsNoTracking().FirstOrDefaultAsync(k => k.MaKhoaHoc == maKhoaHoc, ct);
        if (course == null) return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Không tìm thấy khóa học.", 404);
        if (!course.DaPhatHanh || !await db.MonHocs.AnyAsync(m => m.MaMonHoc == course.MaMonHoc && m.TrangThai, ct))
            return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Khóa học đã ngừng mở bán.", 400);
        if (course.GiaTien < 0) return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Giá khóa học không hợp lệ.", 400);
        if (giaMongDoi.HasValue && giaMongDoi.Value != course.GiaTien)
            return Tv2ServiceResult<PurchaseCourseResultDto>.Fail(
                $"Giá khóa học vừa thay đổi từ {giaMongDoi.Value:N0}đ thành {course.GiaTien:N0}đ. Bạn chưa bị trừ tiền — hãy xem lại giá rồi bấm mua lần nữa.", 409);
        if (!await db.BaiHocs.AnyAsync(b => b.ChuongHoc!.MaKhoaHoc == maKhoaHoc, ct))
            return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Khóa học đang được biên soạn nội dung, chưa mở bán.", 400);

        var student = await db.HoSoHocSinhs.AsNoTracking()
            .Where(h => h.MaHoSoHocSinh == maHoSoHocSinh)
            .Select(h => new { h.MaHoSoHocSinh, h.MaNguoiDung })
            .FirstOrDefaultAsync(ct);
        if (student == null) return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Không tìm thấy hồ sơ học sinh.", 404);

        // Bấm đúp/2 tab: xếp hàng theo (học sinh, khóa) để request sau thấy đăng ký của request trước.
        // In-Memory (demo) không có unique index nên khóa này là lớp chặn chính; SQL Server còn unique index.
        var gate = PurchaseLocks.GetOrAdd((maHoSoHocSinh, maKhoaHoc), _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            return await PurchaseLockedAsync(course, student.MaNguoiDung, maHoSoHocSinh, maKhoaHoc, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private static readonly ConcurrentDictionary<(int HocSinh, int KhoaHoc), SemaphoreSlim> PurchaseLocks = new();

    private async Task<Tv2ServiceResult<PurchaseCourseResultDto>> PurchaseLockedAsync(KhoaHocTriThuc course, int maNguoiDung, int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct)
    {
        // Kiểm tra trước để báo lỗi thân thiện; unique index (SQL Server) chặn lần cuối.
        if (await db.DangKyKhoaHocs.AnyAsync(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == maKhoaHoc, ct))
            return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Bạn đã sở hữu khóa học này.", 409);

        var giaChot = course.GiaTien; // chốt giá tại thời điểm mua
        var dangKy = new DangKyKhoaHoc
        {
            MaHoSoHocSinh = maHoSoHocSinh,
            MaKhoaHoc = maKhoaHoc,
            NgayDangKy = DateTime.UtcNow,
            SoTienThanhToan = giaChot,
            TrangThai = true
        };

        // Transaction bao ngoài: hàm ví (WalletService TV5 / bản tạm TV4) dùng chung transaction này.
        // Thứ tự: TRỪ TIỀN TRƯỚC, GHI ĐĂNG KÝ SAU. Hàm ví có thể tự SaveChanges (vd. tạo ví mới) trước khi
        // kiểm tra số dư; nếu thêm DangKy trước thì DangKy có thể bị lưu dù thanh toán thất bại.
        // Ghi đăng ký lỗi (bấm đúp → unique index) ⇒ rollback cả tiền vừa trừ (SQL Server).
        await using var tx = await Tv2Shared.BeginIfRelationalAsync(db, ct);
        decimal? soDuConLai = null;
        try
        {
            if (giaChot > 0)
            {
                var pay = await walletService.TruTienMuaKhoaHocAsync(maHoSoHocSinh, maKhoaHoc, giaChot, ct);
                if (!pay.Success)
                {
                    if (tx != null) await tx.RollbackAsync(ct);
                    return Tv2ServiceResult<PurchaseCourseResultDto>.Fail(pay.Message, 400);
                }
                soDuConLai = pay.NewBalance;
            }

            db.DangKyKhoaHocs.Add(dangKy);
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            db.Entry(dangKy).State = EntityState.Detached;
            logger.LogWarning(ex, "Mua khóa học #{KhoaHoc} cho HS #{HocSinh} bị trùng/xung đột", maKhoaHoc, maHoSoHocSinh);
            return Tv2ServiceResult<PurchaseCourseResultDto>.Fail("Yêu cầu mua bị trùng hoặc dữ liệu vừa thay đổi. Vui lòng tải lại trang.", 409);
        }

        await SafeNotifyAsync(maNguoiDung, "Đăng ký khóa học thành công",
            giaChot > 0
                ? $"Bạn đã mua khóa \"{course.TenKhoaHoc}\" với giá {giaChot:N0}đ. Chúc bạn học tốt!"
                : $"Bạn đã ghi danh khóa miễn phí \"{course.TenKhoaHoc}\". Chúc bạn học tốt!");

        return Tv2ServiceResult<PurchaseCourseResultDto>.Ok(
            new PurchaseCourseResultDto(dangKy.MaDangKy, maKhoaHoc, course.TenKhoaHoc, giaChot, soDuConLai),
            giaChot > 0 ? "Mua khóa học thành công." : "Ghi danh khóa học miễn phí thành công.",
            201);
    }

    public async Task<Tv2ServiceResult<LessonDto>> GetLessonAsync(int maHoSoHocSinh, int maBaiHoc, CancellationToken ct = default)
    {
        var maKhoaHoc = await (from b in db.BaiHocs.AsNoTracking()
                               join c in db.ChuongHocs.AsNoTracking() on b.MaChuongHoc equals c.MaChuongHoc
                               where b.MaBaiHoc == maBaiHoc
                               select (int?)c.MaKhoaHoc).FirstOrDefaultAsync(ct);
        if (maKhoaHoc == null) return Tv2ServiceResult<LessonDto>.Fail("Không tìm thấy bài học.", 404);

        var course = await LoadCourseTreeAsync(maKhoaHoc.Value, ct);
        if (course == null) return Tv2ServiceResult<LessonDto>.Fail("Không tìm thấy khóa học.", 404);

        var enrolled = await IsEnrolledAsync(maHoSoHocSinh, course.MaKhoaHoc, ct);
        if (!DangMoBan(course) && !enrolled) return Tv2ServiceResult<LessonDto>.Fail("Khóa học đã ngừng phát hành.", 404);

        var lesson = course.ChuongHocs.SelectMany(c => c.BaiHocs).First(b => b.MaBaiHoc == maBaiHoc);
        if (!enrolled && !lesson.MienPhiXemTruoc)
            return Tv2ServiceResult<LessonDto>.Fail("Bạn cần đăng ký khóa học để xem bài này.", 403);

        var completed = enrolled ? await CompletedLessonIdsAsync(maHoSoHocSinh, course.MaKhoaHoc, ct) : new HashSet<int>();
        var conLai = enrolled && !completed.Contains(maBaiHoc)
            ? await GhiNhanMoBaiAsync(maHoSoHocSinh, lesson, ct)
            : 0;
        var outline = BuildOutline(course, enrolled, completed);
        var ordered = outline.SelectMany(c => c.BaiHocs).ToList();
        var idx = ordered.FindIndex(b => b.MaBaiHoc == maBaiHoc);
        var chapter = course.ChuongHocs.First(c => c.MaChuongHoc == lesson.MaChuongHoc);

        return Tv2ServiceResult<LessonDto>.Ok(new LessonDto(
            lesson.MaBaiHoc,
            lesson.TieuDe,
            lesson.VideoUrl,
            lesson.NoiDung,
            lesson.ThoiLuongPhut,
            lesson.MienPhiXemTruoc,
            enrolled,
            completed.Contains(lesson.MaBaiHoc),
            course.MaKhoaHoc,
            course.TenKhoaHoc,
            chapter.TenChuong,
            // Trước/sau = bài gần nhất học sinh được xem (bỏ qua bài đang khóa với người chưa đăng ký).
            ordered.Take(Math.Max(idx, 0)).LastOrDefault(b => b.CoTheXem)?.MaBaiHoc,
            ordered.Skip(idx + 1).FirstOrDefault(b => b.CoTheXem)?.MaBaiHoc,
            enrolled ? Tv2Shared.Percent(completed.Count, ordered.Count) : 0,
            outline,
            conLai,
            course.MonHoc?.TenMonHoc));
    }

    /// <summary>
    /// Ghi thời điểm học sinh mở bài (dòng TienDoBaiHoc chưa hoàn thành, NgayCapNhat = lúc mở) — mốc để kiểm tra
    /// thời gian học tối thiểu khi bấm "hoàn thành". Mở lại trong 6 giờ thì giữ mốc cũ (tải lại trang không phải chờ lại).
    /// Trả số giây còn phải học.
    /// </summary>
    private async Task<int> GhiNhanMoBaiAsync(int maHoSoHocSinh, BaiHoc lesson, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var toiThieu = Tv2Rules.ThoiGianHocToiThieuGiay(lesson.ThoiLuongPhut, courseOptions.ThoiGianHocToiDaGiay);
        if (toiThieu == 0) return 0; // luật đã tắt bằng cấu hình
        var tienDo = await db.TienDoBaiHocs.FirstOrDefaultAsync(t => t.MaHoSoHocSinh == maHoSoHocSinh && t.MaBaiHoc == lesson.MaBaiHoc, ct);
        if (tienDo == null)
        {
            db.TienDoBaiHocs.Add(new TienDoBaiHoc { MaHoSoHocSinh = maHoSoHocSinh, MaBaiHoc = lesson.MaBaiHoc, DaHoanThanh = false, NgayCapNhat = now });
        }
        else if (now - tienDo.NgayCapNhat > Tv2Rules.HieuLucLanMoBai)
        {
            tienDo.NgayCapNhat = now;
        }
        else
        {
            return Math.Max(0, toiThieu - (int)(now - tienDo.NgayCapNhat).TotalSeconds);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Hai tab mở cùng lúc: tab kia đã tạo dòng tiến độ → dùng mốc của tab kia.
            logger.LogInformation(ex, "Mốc mở bài #{Bai} của HS #{HocSinh} đã được ghi đồng thời", lesson.MaBaiHoc, maHoSoHocSinh);
            db.ChangeTracker.Clear();
        }
        return toiThieu;
    }

    public async Task<Tv2ServiceResult<LessonProgressDto>> CompleteLessonAsync(int maHoSoHocSinh, int maBaiHoc, int? thoiGianHocGiay, CancellationToken ct = default)
    {
        var bai = await (from b in db.BaiHocs.AsNoTracking()
                         join c in db.ChuongHocs.AsNoTracking() on b.MaChuongHoc equals c.MaChuongHoc
                         where b.MaBaiHoc == maBaiHoc
                         select new { c.MaKhoaHoc, b.ThoiLuongPhut }).FirstOrDefaultAsync(ct);
        if (bai == null) return Tv2ServiceResult<LessonProgressDto>.Fail("Không tìm thấy bài học.", 404);
        int? maKhoaHoc = bai.MaKhoaHoc;

        // Bài "Học thử" vẫn xem được, nhưng chỉ ghi tiến độ cho học sinh đã đăng ký khóa học.
        if (!await IsEnrolledAsync(maHoSoHocSinh, maKhoaHoc.Value, ct))
            return Tv2ServiceResult<LessonProgressDto>.Fail("Hãy đăng ký khóa học để lưu tiến độ học tập.", 403);

        var giay = Math.Clamp(thoiGianHocGiay ?? 0, 0, 86400);
        var tienDo = await db.TienDoBaiHocs.FirstOrDefaultAsync(t => t.MaHoSoHocSinh == maHoSoHocSinh && t.MaBaiHoc == maBaiHoc, ct);
        var lanDauHoanThanh = tienDo?.DaHoanThanh != true;
        var now = DateTime.UtcNow;

        // Phải mở bài và học đủ thời gian tối thiểu (tính từ lúc mở bài, theo giờ máy chủ — không tin số giây trình duyệt gửi).
        var toiThieuGiay = Tv2Rules.ThoiGianHocToiThieuGiay(bai.ThoiLuongPhut, courseOptions.ThoiGianHocToiDaGiay);
        if (lanDauHoanThanh && toiThieuGiay > 0)
        {
            if (tienDo == null)
                return Tv2ServiceResult<LessonProgressDto>.Fail("Hãy mở bài học và xem video trước khi đánh dấu hoàn thành.", 400);
            var conLai = toiThieuGiay - (int)(now - tienDo.NgayCapNhat).TotalSeconds;
            if (conLai > 0)
                return Tv2ServiceResult<LessonProgressDto>.Fail($"Bạn cần học thêm khoảng {conLai} giây nữa mới đánh dấu hoàn thành được.", 400);
        }
        if (tienDo == null)
        {
            db.TienDoBaiHocs.Add(new TienDoBaiHoc
            {
                MaHoSoHocSinh = maHoSoHocSinh,
                MaBaiHoc = maBaiHoc,
                DaHoanThanh = true,
                ThoiGianHocGiay = giay,
                NgayHoanThanhLanDau = now,
                NgayCapNhat = now
            });
        }
        else
        {
            tienDo.NgayHoanThanhLanDau ??= lanDauHoanThanh ? now : tienDo.NgayCapNhat;
            tienDo.DaHoanThanh = true;
            tienDo.ThoiGianHocGiay = Math.Max(tienDo.ThoiGianHocGiay, giay);
            tienDo.NgayCapNhat = now;
        }

        // Nhiệm vụ "Học bài" (TV3): chỉ tính lần đầu hoàn thành mỗi bài; lưu cùng lúc với tiến độ bài.
        if (lanDauHoanThanh)
            await Tv2Shared.TryRecordMissionAsync(db, missions, logger, maHoSoHocSinh, Tv2Rules.NhiemVuHocBai, maBaiHoc);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Hai tab cùng bấm "hoàn thành": bản ghi đã được tab kia tạo → coi như thành công.
            logger.LogInformation(ex, "Tiến độ bài #{Bai} của HS #{HocSinh} đã được ghi đồng thời", maBaiHoc, maHoSoHocSinh);
            db.ChangeTracker.Clear();
        }

        var (done, total) = await CountProgressAsync(maHoSoHocSinh, maKhoaHoc.Value, ct);
        return Tv2ServiceResult<LessonProgressDto>.Ok(
            new LessonProgressDto(maBaiHoc, true, done, total, Tv2Shared.Percent(done, total)),
            "Đã đánh dấu hoàn thành bài học.");
    }
}
