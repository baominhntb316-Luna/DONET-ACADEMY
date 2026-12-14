using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

public static class TutoringConcurrencyLocks
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> BookingLocks = new();
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> TeacherLocks = new();
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> StudentLocks = new();

    public static SemaphoreSlim GetBookingLock(int maDatLich) => BookingLocks.GetOrAdd(maDatLich, _ => new SemaphoreSlim(1, 1));
    public static SemaphoreSlim GetTeacherLock(int maHoSoGiaoVien) => TeacherLocks.GetOrAdd(maHoSoGiaoVien, _ => new SemaphoreSlim(1, 1));
    public static SemaphoreSlim GetStudentLock(int maHoSoHocSinh) => StudentLocks.GetOrAdd(maHoSoHocSinh, _ => new SemaphoreSlim(1, 1));
}

/// <summary>
/// Dịch vụ Gia sư 1-1: Lịch rảnh giáo viên, Đặt lịch + Escrow (Optimistic Concurrency),
/// Phiên học 1-1 & Nghiệm thu (tự động quyết toán), Đánh giá buổi học (Module 5, 6, 8 — TV4).
/// </summary>
public sealed class TutoringService(
    ApplicationDbContext db,
    ITeacherEligibilityService eligibilityService,
    IWalletService walletService,
    INotificationService notificationService,
    ILogger<TutoringService> logger) : ITutoringService
{
    private const int MinSlotDurationMinutes = 45;
    private const int MaxSlotDurationMinutes = 105;
    private const int MaxTemporaryLeaveMinutes = 10;
    private const double MaxTemporaryLeaveSeconds = MaxTemporaryLeaveMinutes * 60.0;
    private const int UnloadConfirmationMinutes = 1;
    private const double UnloadConfirmationSeconds = UnloadConfirmationMinutes * 60.0;
    private const double UnloadGraceSeconds = 6.0;
    private const double HeartbeatTimeoutSeconds = 75.0;
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> _slotLocks = new();

    private static SemaphoreSlim GetSlotLock(int maLichRanh) =>
        _slotLocks.GetOrAdd(maLichRanh, static _ => new SemaphoreSlim(1, 1));

    internal sealed record SessionSystemState(
        DateTime? StudentLeaveUtc,
        DateTime? TeacherLeaveUtc,
        DateTime? StudentUnloadUtc,
        DateTime? TeacherUnloadUtc,
        DateTime? StudentAliveUtc,
        DateTime? TeacherAliveUtc,
        bool StudentAbsent,
        bool TeacherAbsent,
        bool StudentDropped,
        bool StartedOk,
        int StudentLeaveAccumulatedSeconds = 0,
        int TeacherLeaveAccumulatedSeconds = 0);

    internal static class SessionNoteStateHelper
    {
        private static readonly Regex StudentLeaveTagRegex = new(@"\[SYS:HS_ROI=(\d{8}T\d{6}Z)\]", RegexOptions.Compiled);
        private static readonly Regex TeacherLeaveTagRegex = new(@"\[SYS:GV_ROI=(\d{8}T\d{6}Z)\]", RegexOptions.Compiled);
        private static readonly Regex StudentUnloadTagRegex = new(@"\[SYS:HS_UNLOAD=(\d{8}T\d{6}Z)\]", RegexOptions.Compiled);
        private static readonly Regex TeacherUnloadTagRegex = new(@"\[SYS:GV_UNLOAD=(\d{8}T\d{6}Z)\]", RegexOptions.Compiled);
        private static readonly Regex StudentAliveTagRegex = new(@"\[SYS:HS_ALIVE=(\d{8}T\d{6}Z)\]", RegexOptions.Compiled);
        private static readonly Regex TeacherAliveTagRegex = new(@"\[SYS:GV_ALIVE=(\d{8}T\d{6}Z)\]", RegexOptions.Compiled);
        private static readonly Regex StudentAbsentTagRegex = new(@"\[SYS:HS_ABSENT=1\]", RegexOptions.Compiled);
        private static readonly Regex TeacherAbsentTagRegex = new(@"\[SYS:GV_ABSENT=1\]", RegexOptions.Compiled);
        private static readonly Regex StudentDroppedTagRegex = new(@"\[SYS:HS_DROPPED=1\]", RegexOptions.Compiled);
        private static readonly Regex StartedOkTagRegex = new(@"\[SYS:STARTED_OK=1\]", RegexOptions.Compiled);
        private static readonly Regex StudentAccumulatedTagRegex = new(@"\[SYS:HS_ROI_TONG=(\d+)\]", RegexOptions.Compiled);
        private static readonly Regex TeacherAccumulatedTagRegex = new(@"\[SYS:GV_ROI_TONG=(\d+)\]", RegexOptions.Compiled);
        private static readonly Regex AnyLeaveTagRegex = new(@"\s*\[SYS:[^\]]*\]\s*", RegexOptions.Compiled);

        private static DateTime? ParseLeaveTag(string? note, Regex regex)
        {
            if (string.IsNullOrWhiteSpace(note)) return null;
            var match = regex.Match(note);
            if (!match.Success) return null;
            return DateTime.TryParseExact(
                match.Groups[1].Value,
                "yyyyMMdd'T'HHmmss'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var dt)
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                : null;
        }

        private static int ParseIntTag(string? note, Regex regex)
        {
            if (string.IsNullOrWhiteSpace(note)) return 0;
            var match = regex.Match(note);
            return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var val)
                ? Math.Max(0, val)
                : 0;
        }

        public static SessionSystemState Parse(string? note) => new(
            ParseLeaveTag(note, StudentLeaveTagRegex),
            ParseLeaveTag(note, TeacherLeaveTagRegex),
            ParseLeaveTag(note, StudentUnloadTagRegex),
            ParseLeaveTag(note, TeacherUnloadTagRegex),
            ParseLeaveTag(note, StudentAliveTagRegex),
            ParseLeaveTag(note, TeacherAliveTagRegex),
            !string.IsNullOrWhiteSpace(note) && StudentAbsentTagRegex.IsMatch(note),
            !string.IsNullOrWhiteSpace(note) && TeacherAbsentTagRegex.IsMatch(note),
            !string.IsNullOrWhiteSpace(note) && StudentDroppedTagRegex.IsMatch(note),
            !string.IsNullOrWhiteSpace(note) && StartedOkTagRegex.IsMatch(note),
            ParseIntTag(note, StudentAccumulatedTagRegex),
            ParseIntTag(note, TeacherAccumulatedTagRegex));

        public static string? Strip(string? note)
        {
            if (string.IsNullOrWhiteSpace(note)) return null;
            var cleaned = AnyLeaveTagRegex.Replace(note, " ").Trim();
            return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
        }

        public static string? With(string? note, SessionSystemState state)
        {
            var clean = Strip(note);
            var tags = new List<string>(12);
            if (state.StudentLeaveUtc.HasValue)
                tags.Add($"[SYS:HS_ROI={state.StudentLeaveUtc.Value.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}]");
            if (state.TeacherLeaveUtc.HasValue)
                tags.Add($"[SYS:GV_ROI={state.TeacherLeaveUtc.Value.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}]");
            if (state.StudentUnloadUtc.HasValue)
                tags.Add($"[SYS:HS_UNLOAD={state.StudentUnloadUtc.Value.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}]");
            if (state.TeacherUnloadUtc.HasValue)
                tags.Add($"[SYS:GV_UNLOAD={state.TeacherUnloadUtc.Value.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}]");
            if (state.StudentAliveUtc.HasValue)
                tags.Add($"[SYS:HS_ALIVE={state.StudentAliveUtc.Value.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}]");
            if (state.TeacherAliveUtc.HasValue)
                tags.Add($"[SYS:GV_ALIVE={state.TeacherAliveUtc.Value.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}]");
            if (state.StudentAbsent)
                tags.Add("[SYS:HS_ABSENT=1]");
            if (state.TeacherAbsent)
                tags.Add("[SYS:GV_ABSENT=1]");
            if (state.StudentDropped)
                tags.Add("[SYS:HS_DROPPED=1]");
            if (state.StartedOk)
                tags.Add("[SYS:STARTED_OK=1]");
            if (state.StudentLeaveAccumulatedSeconds > 0)
                tags.Add($"[SYS:HS_ROI_TONG={state.StudentLeaveAccumulatedSeconds}]");
            if (state.TeacherLeaveAccumulatedSeconds > 0)
                tags.Add($"[SYS:GV_ROI_TONG={state.TeacherLeaveAccumulatedSeconds}]");

            if (tags.Count == 0) return clean;

            var tagBlock = string.Join(" ", tags);
            if (string.IsNullOrEmpty(clean)) return tagBlock;

            const int maxLen = 500;
            var maxCleanLen = maxLen - 1 - tagBlock.Length;
            if (clean.Length > maxCleanLen)
                clean = clean[..Math.Max(0, maxCleanLen)].TrimEnd();

            return string.IsNullOrEmpty(clean) ? tagBlock : $"{clean} {tagBlock}";
        }

        public static string SetTeacherLeaveIfMissing(string? note, DateTime nowUtc)
        {
            var state = Parse(note);
            if (state.TeacherLeaveUtc.HasValue)
                return With(note, state) ?? string.Empty;

            return With(note, state with { TeacherLeaveUtc = nowUtc }) ?? string.Empty;
        }
    }

    private static byte[] NextRowVersion() => Guid.NewGuid().ToByteArray().Take(8).ToArray();

    private static DateTime AsUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? dt) =>
        dt.HasValue ? AsUtc(dt.Value) : null;

    private static DateTime GetRequiredCompletionUtc(DateTime startUtc, DateTime endUtc)
    {
        var start = AsUtc(startUtc);
        var end = AsUtc(endUtc);
        return start + TimeSpan.FromTicks((long)Math.Ceiling((end - start).Ticks * 0.96));
    }

    private static DateTime? ParseStudentLeaveTime(string? note) => SessionNoteStateHelper.Parse(note).StudentLeaveUtc;

    private static DateTime? ParseTeacherLeaveTime(string? note) => SessionNoteStateHelper.Parse(note).TeacherLeaveUtc;

    private static SessionSystemState ParseSystemState(string? note) => SessionNoteStateHelper.Parse(note);

    private static string? StripSystemTags(string? note) => SessionNoteStateHelper.Strip(note);

    private static string? WithSystemState(string? note, SessionSystemState state) => SessionNoteStateHelper.With(note, state);

    private Task<int?> GetBookingIdBySessionAsync(int maPhienHoc, CancellationToken ct) =>
        db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => p.MaPhienHoc == maPhienHoc)
            .Select(p => (int?)p.MaDatLich)
            .FirstOrDefaultAsync(ct);

    private static string? WithLeaveTags(string? note, DateTime? studentLeaveUtc, DateTime? teacherLeaveUtc)
    {
        var current = ParseSystemState(note);
        return WithSystemState(note, current with
        {
            StudentLeaveUtc = studentLeaveUtc,
            TeacherLeaveUtc = teacherLeaveUtc
        });
    }

    private static string BuoiTrongNgay(DateTime vnTime) => vnTime.Hour switch
    {
        < 12 => "Sáng",
        < 18 => "Chiều",
        _ => "Tối"
    };

    private static DateTime NormalizeToUtc(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt.AddHours(-7), DateTimeKind.Utc) // Giờ Việt Nam (UTC+7)
    };

    private static DateTime ToUtcFilter(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
    };

    private static string? EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : null;

    private async Task<double> GetActiveCommissionRateAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var policy = await db.ChinhSachHoaHongs
            .AsNoTracking()
            .Where(c => c.HieuLuc && c.NgayApDung <= now && (c.HieuLucDen == null || c.HieuLucDen > now))
            .OrderByDescending(c => c.NgayApDung)
            .ThenByDescending(c => c.MaChinhSachHoaHong)
            .FirstOrDefaultAsync(ct);

        return policy?.TiLeSanNhan ?? 0.20;
    }

    private Task<PhienHoc1V1?> LoadSessionForProcessingAsync(int maPhienHoc, CancellationToken ct) =>
        db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == maPhienHoc, ct);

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

    private static (bool IsClosedByViolationOrAbsence, string? ClosedLabel, bool CanReview) ResolveClosureInfo(
        DatLich? booking,
        PhienHoc1V1? session,
        SessionSystemState? parsedState = null)
    {
        if (booking == null || session == null)
            return (false, null, false);

        var state = parsedState ?? ParseSystemState(session.GhiChuBuoiHoc);
        var note = StripSystemTags(session.GhiChuBuoiHoc) ?? string.Empty;

        var isAdminManualCancel = booking.YeuCauHuyBuoi != null
            && booking.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.DaDuyet
            && booking.YeuCauHuyBuoi.NguoiDuyet.HasValue;

        if (session.TrangThai == TrangThaiPhienHoc.VangMat && !isAdminManualCancel)
        {
            if (note.Contains("cả giáo viên và học sinh đều rời phòng", StringComparison.OrdinalIgnoreCase))
                return (true, "Đã đóng (cả hai rời phòng)", false);

            if (session.GioVaoGiaoVien.HasValue || note.Contains("rời phòng dạy quá", StringComparison.OrdinalIgnoreCase))
                return (true, "Đã đóng (GV rời phòng)", false);

            if (!session.GioVaoGiaoVien.HasValue && (!session.GioVaoHocSinh.HasValue || state.StudentAbsent || note.Contains("cả giáo viên và học sinh", StringComparison.OrdinalIgnoreCase)))
                return (true, "Đã đóng (cả hai vắng mặt)", false);

            return (true, "Đã đóng (GV vắng mặt)", false);
        }

        if (session.DaHoanThanhNghiemThu)
        {
            var isStudentDropped = state.StudentDropped || (session.GioVaoHocSinh.HasValue && state.StudentAbsent);
            if (isStudentDropped)
                return (true, "Đã đóng (HS rời phòng)", false);

            if (!session.GioVaoHocSinh.HasValue)
                return (true, "Đã đóng (HS vắng mặt)", false);

            if (!session.GioVaoGiaoVien.HasValue)
                return (true, "Đã đóng (vắng mặt)", false);
        }

        var canReview = booking.TrangThai == TrangThaiDatLich.HoanThanh
            && booking.DanhGia == null
            && session.GioVaoGiaoVien.HasValue
            && session.GioVaoHocSinh.HasValue
            && !state.StudentAbsent
            && !state.StudentDropped;

        return (false, null, canReview);
    }

    private static SlotDto MapSlot(LichRanhGiaoVien slot, string? studentName = null)
    {
        var booking = slot.DatLichs.FirstOrDefault();
        var (closedViolation, closedLabel, _) = ResolveClosureInfo(booking, booking?.PhienHoc1V1);
        return new(
            slot.MaLichRanh,
            slot.MaHoSoGiaoVien,
            slot.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên DONET",
            slot.MaMonHoc,
            slot.MonHoc?.TenMonHoc ?? "Môn học",
            AsUtc(slot.ThoiGianBatDau),
            AsUtc(slot.ThoiGianKetThuc),
            slot.GiaTien,
            slot.TrangThai.ToString(),
            EncodeRowVersion(slot.RowVersion),
            studentName,
            closedViolation,
            closedLabel);
    }

    private static BookingDto MapBooking(DatLich d)
    {
        var slot = d.LichRanhGiaoVien;
        var policy = d.ChinhSachHuy;
        var (closedViolation, closedLabel, canReview) = ResolveClosureInfo(d, d.PhienHoc1V1);
        return new BookingDto(
            d.MaDatLich,
            d.MaLichRanh,
            d.MaHoSoHocSinh,
            d.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            slot?.MaHoSoGiaoVien ?? 0,
            slot?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên",
            slot?.MonHoc?.TenMonHoc ?? "Môn học",
            AsUtc(slot?.ThoiGianBatDau ?? d.ThoiGianDat),
            AsUtc(slot?.ThoiGianKetThuc ?? d.ThoiGianDat.AddMinutes(90)),
            d.GiaTien,
            AsUtc(d.ThoiGianDat),
            d.TrangThai.ToString(),
            d.PhienHoc1V1?.MaPhienHoc,
            d.PhienHoc1V1?.MaPhong,
            d.PhienHoc1V1?.LinkPhongHoc,
            d.PhienHoc1V1?.TrangThai.ToString(),
            d.PhienHoc1V1?.DaHoanThanhNghiemThu ?? false,
            d.YeuCauHuyBuoi != null,
            d.YeuCauHuyBuoi?.TrangThai.ToString(),
            d.DanhGia != null,
            policy?.SoGioTruocBuoiHoc ?? 48,
            policy?.TiLeHoanTien ?? 1.0,
            closedViolation,
            closedLabel,
            canReview);
    }

    private static SessionDto MapSession(PhienHoc1V1 p, double activePlatformRate = 0.20)
    {
        var d = p.DatLich!;
        var slot = d.LichRanhGiaoVien;
        var state = ParseSystemState(p.GhiChuBuoiHoc);
        var now = DateTime.UtcNow;
        var hsDisconnected = !state.StudentLeaveUtc.HasValue
            && state.StudentUnloadUtc.HasValue
            && (now - state.StudentUnloadUtc.Value).TotalSeconds >= UnloadGraceSeconds;
        var gvDisconnected = !state.TeacherLeaveUtc.HasValue
            && state.TeacherUnloadUtc.HasValue
            && (now - state.TeacherUnloadUtc.Value).TotalSeconds >= UnloadGraceSeconds;
        var cleanNote = StripSystemTags(p.GhiChuBuoiHoc);
        var (closedViolation, closedLabel, canReview) = ResolveClosureInfo(d, p, state);
        return new SessionDto(
            p.MaPhienHoc,
            p.MaDatLich,
            p.MaPhong,
            p.LinkPhongHoc,
            slot?.MonHoc?.TenMonHoc ?? "Môn học",
            d.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            slot?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên",
            AsUtc(slot?.ThoiGianBatDau ?? d.ThoiGianDat),
            AsUtc(slot?.ThoiGianKetThuc ?? d.ThoiGianDat.AddMinutes(90)),
            d.GiaTien,
            AsUtc(p.GioVaoHocSinh),
            AsUtc(p.GioVaoGiaoVien),
            AsUtc(p.ThoiGianVaoThucTe),
            AsUtc(p.KetThucThucTe),
            p.TrangThai.ToString(),
            p.DaHoanThanhNghiemThu,
            cleanNote,
            state.StudentLeaveUtc.HasValue,
            state.StudentLeaveUtc,
            state.TeacherLeaveUtc.HasValue,
            state.TeacherLeaveUtc,
            hsDisconnected,
            gvDisconnected,
            d.YeuCauHuyBuoi != null,
            d.YeuCauHuyBuoi?.TrangThai.ToString(),
            activePlatformRate,
            d.TrangThai.ToString(),
            state.StudentLeaveAccumulatedSeconds,
            state.TeacherLeaveAccumulatedSeconds,
            closedViolation,
            closedLabel,
            canReview);
    }

    private static ReviewDto MapReview(DanhGia r)
    {
        var d = r.DatLich;
        var slot = d?.LichRanhGiaoVien;
        return new ReviewDto(
            r.MaDanhGia,
            r.MaDatLich,
            d?.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            slot?.MonHoc?.TenMonHoc ?? "Môn học",
            r.SoSao,
            r.BinhLuan,
            AsUtc(r.NgayDanhGia),
            slot?.MaHoSoGiaoVien ?? 0,
            slot?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên",
            d?.MaHoSoHocSinh ?? 0,
            AsUtc(slot?.ThoiGianBatDau));
    }

    public async Task<List<TutorListItemDto>> GetApprovedTutorsAsync(int? maMonHoc = null, string? search = null, decimal? maxPrice = null, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var teachers = await db.HoSoGiaoViens
            .AsNoTracking()
            .Include(g => g.NguoiDung).ThenInclude(n => n!.TaiKhoan)
            .Include(g => g.LichRanhGiaoViens.Where(s => s.TrangThai == TrangThaiLichRanh.Trong && s.ThoiGianBatDau > now && s.MonHoc != null && s.MonHoc.TrangThai))
                .ThenInclude(l => l.MonHoc)
            .Where(g => g.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                        g.NguoiDung != null &&
                        g.NguoiDung.TaiKhoan != null &&
                        g.NguoiDung.TaiKhoan.TrangThai == true)
            .OrderByDescending(g => g.DanhGiaTB)
            .ThenByDescending(g => g.SoNamKinhNghiem)
            .ToListAsync(ct);

        var teacherIds = teachers.Select(t => t.MaHoSoGiaoVien).ToList();
        var subjectMap = await db.MonHocs.AsNoTracking().ToDictionaryAsync(m => m.MaMonHoc, m => m.TenMonHoc, ct);
        var approvedTeacherSubjects = await db.GiaoVien_MonHocs
            .AsNoTracking()
            .Where(gm => teacherIds.Contains(gm.MaHoSoGiaoVien) &&
                         gm.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                         gm.MonHoc != null &&
                         gm.MonHoc.TrangThai)
            .ToListAsync(ct);

        var reviewCounts = await db.DanhGias
            .AsNoTracking()
            .Where(r => r.DatLich != null && r.DatLich.LichRanhGiaoVien != null)
            .GroupBy(r => r.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien)
            .Select(g => new { TeacherId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TeacherId, x => x.Count, ct);

        var keyword = search?.Trim();
        var results = new List<TutorListItemDto>();

        foreach (var g in teachers)
        {
            var approvedSubjects = approvedTeacherSubjects
                .Where(m => m.MaHoSoGiaoVien == g.MaHoSoGiaoVien)
                .ToList();

            if (maMonHoc.HasValue && !approvedSubjects.Any(m => m.MaMonHoc == maMonHoc.Value))
                continue;

            var name = g.NguoiDung?.HoTen ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var matchesName = name.Contains(keyword, StringComparison.OrdinalIgnoreCase);
                var matchesBio = (g.GioiThieu ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase);
                var matchesSubject = approvedSubjects.Any(m => subjectMap.GetValueOrDefault(m.MaMonHoc, string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase));
                if (!matchesName && !matchesBio && !matchesSubject)
                    continue;
            }

            var availableSlots = g.LichRanhGiaoViens
                .Where(s => s.TrangThai == TrangThaiLichRanh.Trong && s.ThoiGianBatDau > now && s.MonHoc != null && s.MonHoc.TrangThai)
                .Where(s => !maMonHoc.HasValue || s.MaMonHoc == maMonHoc.Value)
                .Where(s => !maxPrice.HasValue || s.GiaTien <= maxPrice.Value)
                .OrderBy(s => s.ThoiGianBatDau)
                .Select(s => new SlotDto(
                    s.MaLichRanh,
                    s.MaHoSoGiaoVien,
                    name,
                    s.MaMonHoc,
                    s.MonHoc?.TenMonHoc ?? "Môn học",
                    AsUtc(s.ThoiGianBatDau),
                    AsUtc(s.ThoiGianKetThuc),
                    s.GiaTien,
                    s.TrangThai.ToString(),
                    EncodeRowVersion(s.RowVersion)))
                .ToList();

            if (maxPrice.HasValue &&
                availableSlots.Count == 0 &&
                !approvedSubjects
                    .Where(m => !maMonHoc.HasValue || m.MaMonHoc == maMonHoc.Value)
                    .Any(m => m.GiaTienMoiGio <= maxPrice.Value))
                continue;

            var reviewCount = reviewCounts.GetValueOrDefault(g.MaHoSoGiaoVien, 0);
            var ratingAvg = reviewCount == 0 ? 0.0 : Math.Round(g.DanhGiaTB, 2);

            results.Add(new TutorListItemDto(
                g.MaHoSoGiaoVien,
                name,
                g.GioiThieu,
                g.BangCapChungChi,
                g.SoNamKinhNghiem,
                ratingAvg,
                reviewCount,
                approvedSubjects.Select(m => new TutorSubjectRateDto(m.MaMonHoc, subjectMap.GetValueOrDefault(m.MaMonHoc, "Môn học"), m.GiaTienMoiGio, m.TrinhDo)).ToList(),
                availableSlots));
        }

        return results
            .OrderByDescending(t => t.TongDanhGia > 0 ? 1 : 0)
            .ThenByDescending(t => t.DanhGiaTB)
            .ThenByDescending(t => t.TongDanhGia)
            .ThenByDescending(t => t.SoNamKinhNghiem)
            .ToList();
    }

    public async Task<TeacherSchedulePageDto> GetTeacherScheduleAsync(int maHoSoGiaoVien, CancellationToken ct = default)
    {
        var slots = await db.LichRanhGiaoViens
            .AsNoTracking()
            .Include(x => x.MonHoc)
            .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(x => x.DatLichs).ThenInclude(d => d.HoSoHocSinh).ThenInclude(hs => hs!.NguoiDung)
            .Include(x => x.DatLichs).ThenInclude(d => d.PhienHoc1V1)
            .Include(x => x.DatLichs).ThenInclude(d => d.YeuCauHuyBuoi)
            .Where(x => x.MaHoSoGiaoVien == maHoSoGiaoVien)
            .OrderByDescending(x => x.ThoiGianBatDau)
            .ToListAsync(ct);

        var approvedSubjectIds = await db.GiaoVien_MonHocs
            .AsNoTracking()
            .Where(x => x.MaHoSoGiaoVien == maHoSoGiaoVien && x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet)
            .Select(x => x.MaMonHoc)
            .ToListAsync(ct);

        var approvedSubjects = await db.MonHocs
            .AsNoTracking()
            .Where(m => approvedSubjectIds.Contains(m.MaMonHoc) && m.TrangThai)
            .Select(m => new LookupDto(m.MaMonHoc, m.TenMonHoc))
            .ToListAsync(ct);

        var slotDtos = slots.Select(s =>
        {
            var bookedStudent = s.DatLichs.FirstOrDefault()?.HoSoHocSinh?.NguoiDung?.HoTen;
            return MapSlot(s, bookedStudent);
        }).ToList();

        return new TeacherSchedulePageDto(slotDtos, approvedSubjects);
    }

    public async Task<Tv4ServiceResult<SlotDto>> CreateSlotAsync(int maHoSoGiaoVien, CreateSlotRequest request, CancellationToken ct = default)
    {
        if (request.GiaTien < 50000m || request.GiaTien > 100000000m || request.GiaTien != decimal.Truncate(request.GiaTien))
            return Tv4ServiceResult<SlotDto>.Fail("Học phí một buổi học phải là số nguyên từ 50.000đ đến 100.000.000đ.", 400);

        var start = NormalizeToUtc(request.ThoiGianBatDau);
        var end = NormalizeToUtc(request.ThoiGianKetThuc);

        if (start <= DateTime.UtcNow.AddMinutes(10))
            return Tv4ServiceResult<SlotDto>.Fail("Thời gian bắt đầu ca dạy phải ở tương lai (ít nhất sau hiện tại 10 phút).", 400);
        if ((end - start).TotalMinutes < MinSlotDurationMinutes)
            return Tv4ServiceResult<SlotDto>.Fail($"Thời lượng một buổi học 1-1 tối thiểu phải từ {MinSlotDurationMinutes} phút trở lên.", 400);
        if ((end - start).TotalMinutes > MaxSlotDurationMinutes)
            return Tv4ServiceResult<SlotDto>.Fail($"Thời lượng một buổi học 1-1 tối đa 1 giờ 45 phút ({MaxSlotDurationMinutes} phút).", 400);

        var teacherLock = TutoringConcurrencyLocks.GetTeacherLock(maHoSoGiaoVien);
        await teacherLock.WaitAsync(ct);
        try
        {
            if (!await eligibilityService.CanTeachAsync(maHoSoGiaoVien, request.MaMonHoc, ct))
                return Tv4ServiceResult<SlotDto>.Fail("Hồ sơ giáo viên hoặc môn học này chưa được Admin duyệt giảng dạy.", 403);

            var hasOverlap = await db.LichRanhGiaoViens.AnyAsync(x =>
                x.MaHoSoGiaoVien == maHoSoGiaoVien &&
                x.TrangThai != TrangThaiLichRanh.DaHuy &&
                x.TrangThai != TrangThaiLichRanh.HoanThanh &&
                x.ThoiGianBatDau < end &&
                x.ThoiGianKetThuc > start, ct);

            if (hasOverlap)
                return Tv4ServiceResult<SlotDto>.Fail("Khung giờ này bị trùng với một ca dạy khác của bạn.", 409);

            var slot = new LichRanhGiaoVien
            {
                MaHoSoGiaoVien = maHoSoGiaoVien,
                MaMonHoc = request.MaMonHoc,
                ThoiGianBatDau = start,
                ThoiGianKetThuc = end,
                GiaTien = request.GiaTien,
                TrangThai = TrangThaiLichRanh.Trong,
                RowVersion = db.Database.IsRelational() ? null : NextRowVersion()
            };

            db.LichRanhGiaoViens.Add(slot);
            await db.SaveChangesAsync(ct);

            var loaded = await db.LichRanhGiaoViens
                .AsNoTracking()
                .Include(x => x.MonHoc)
                .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
                .FirstAsync(x => x.MaLichRanh == slot.MaLichRanh, ct);

            return Tv4ServiceResult<SlotDto>.Ok(MapSlot(loaded), "Mở khung giờ rảnh mới thành công.", 201);
        }
        finally
        {
            teacherLock.Release();
        }
    }

    public async Task<Tv4ServiceResult<SlotDto>> UpdateSlotAsync(int maHoSoGiaoVien, int maLichRanh, UpdateSlotRequest request, CancellationToken ct = default)
    {
        if (request.GiaTien < 50000m || request.GiaTien > 100000000m || request.GiaTien != decimal.Truncate(request.GiaTien))
            return Tv4ServiceResult<SlotDto>.Fail("Học phí một buổi học phải là số nguyên từ 50.000đ đến 100.000.000đ.", 400);

        var start = NormalizeToUtc(request.ThoiGianBatDau);
        var end = NormalizeToUtc(request.ThoiGianKetThuc);
        if (start <= DateTime.UtcNow.AddMinutes(10))
            return Tv4ServiceResult<SlotDto>.Fail("Thời gian bắt đầu ca dạy phải ở tương lai (ít nhất sau hiện tại 10 phút).", 400);
        if ((end - start).TotalMinutes < MinSlotDurationMinutes)
            return Tv4ServiceResult<SlotDto>.Fail($"Thời lượng một buổi học 1-1 tối thiểu phải từ {MinSlotDurationMinutes} phút trở lên.", 400);
        if ((end - start).TotalMinutes > MaxSlotDurationMinutes)
            return Tv4ServiceResult<SlotDto>.Fail($"Thời lượng một buổi học 1-1 tối đa 1 giờ 45 phút ({MaxSlotDurationMinutes} phút).", 400);

        var teacherLock = TutoringConcurrencyLocks.GetTeacherLock(maHoSoGiaoVien);
        await teacherLock.WaitAsync(ct);
        try
        {
            var slotLock = GetSlotLock(maLichRanh);
            await slotLock.WaitAsync(ct);
            try
            {
                var slot = await db.LichRanhGiaoViens
                    .Include(x => x.MonHoc)
                    .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
                    .FirstOrDefaultAsync(x => x.MaLichRanh == maLichRanh, ct);

                if (slot == null)
                    return Tv4ServiceResult<SlotDto>.Fail("Không tìm thấy khung giờ rảnh.", 404);
                if (slot.MaHoSoGiaoVien != maHoSoGiaoVien)
                    return Tv4ServiceResult<SlotDto>.Fail("Bạn không có quyền sửa khung giờ của giáo viên khác.", 403);
                if (slot.TrangThai != TrangThaiLichRanh.Trong)
                    return Tv4ServiceResult<SlotDto>.Fail("Chỉ được chỉnh sửa khung giờ đang ở trạng thái Trống.", 409);

                if (!await eligibilityService.CanTeachAsync(maHoSoGiaoVien, request.MaMonHoc, ct))
                    return Tv4ServiceResult<SlotDto>.Fail("Môn học này chưa được Admin duyệt giảng dạy.", 403);

                if (slot.RowVersion is { Length: > 0 } && string.IsNullOrWhiteSpace(request.RowVersionBase64))
                    return Tv4ServiceResult<SlotDto>.Fail("Thiếu thông tin đồng bộ khung giờ. Vui lòng tải lại trang.", 400);

                if (!string.IsNullOrWhiteSpace(request.RowVersionBase64))
                {
                    byte[] providedVersion;
                    try { providedVersion = Convert.FromBase64String(request.RowVersionBase64); }
                    catch { return Tv4ServiceResult<SlotDto>.Fail("Thông tin đồng bộ khung giờ không hợp lệ. Vui lòng tải lại trang.", 400); }

                    if (slot.RowVersion is { Length: > 0 } && !slot.RowVersion.SequenceEqual(providedVersion))
                        return Tv4ServiceResult<SlotDto>.Fail("Khung giờ đã thay đổi bởi thao tác khác. Vui lòng tải lại.", 409);

                    if (db.Database.IsRelational())
                        db.Entry(slot).Property(x => x.RowVersion).OriginalValue = providedVersion;
                }

                var hasOverlap = await db.LichRanhGiaoViens.AnyAsync(x =>
                    x.MaHoSoGiaoVien == maHoSoGiaoVien &&
                    x.MaLichRanh != maLichRanh &&
                    x.TrangThai != TrangThaiLichRanh.DaHuy &&
                    x.TrangThai != TrangThaiLichRanh.HoanThanh &&
                    x.ThoiGianBatDau < end &&
                    x.ThoiGianKetThuc > start, ct);

                if (hasOverlap)
                    return Tv4ServiceResult<SlotDto>.Fail("Khung giờ cập nhật bị trùng với một ca dạy khác.", 409);

                slot.MaMonHoc = request.MaMonHoc;
                slot.ThoiGianBatDau = start;
                slot.ThoiGianKetThuc = end;
                slot.GiaTien = request.GiaTien;
                if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();

                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException)
                {
                    return Tv4ServiceResult<SlotDto>.Fail("Khung giờ vừa được đặt hoặc cập nhật đồng thời.", 409);
                }

                await db.Entry(slot).Reference(x => x.MonHoc).LoadAsync(ct);
                return Tv4ServiceResult<SlotDto>.Ok(MapSlot(slot), "Đã cập nhật khung giờ rảnh.");
            }
            finally
            {
                slotLock.Release();
            }
        }
        finally
        {
            teacherLock.Release();
        }
    }

    public async Task<Tv4ServiceResult<bool>> DeleteSlotAsync(int maHoSoGiaoVien, int maLichRanh, CancellationToken ct = default)
    {
        var slotLock = GetSlotLock(maLichRanh);
        await slotLock.WaitAsync(ct);
        try
        {
            var slot = await db.LichRanhGiaoViens.FirstOrDefaultAsync(x => x.MaLichRanh == maLichRanh, ct);
            if (slot == null) return Tv4ServiceResult<bool>.Fail("Không tìm thấy khung giờ.", 404);
            if (slot.MaHoSoGiaoVien != maHoSoGiaoVien)
                return Tv4ServiceResult<bool>.Fail("Bạn không có quyền xóa khung giờ này.", 403);
            if (await db.DatLichs.AnyAsync(d => d.MaLichRanh == maLichRanh, ct))
                return Tv4ServiceResult<bool>.Fail("Không thể xóa khung giờ đã có học sinh đặt.", 409);
            if (slot.TrangThai != TrangThaiLichRanh.Trong)
                return Tv4ServiceResult<bool>.Fail("Chỉ có thể xóa khung giờ đang ở trạng thái Trống.", 409);

            try
            {
                db.LichRanhGiaoViens.Remove(slot);
                await db.SaveChangesAsync(ct);
                return Tv4ServiceResult<bool>.Ok(true, "Đã xóa khung giờ rảnh.");
            }
            catch (DbUpdateConcurrencyException)
            {
                return Tv4ServiceResult<bool>.Fail("Khung giờ vừa được đặt hoặc thay đổi đồng thời, không thể xóa.", 409);
            }
            catch (DbUpdateException)
            {
                return Tv4ServiceResult<bool>.Fail("Không thể xóa khung giờ vì đã có học sinh đặt lịch.", 409);
            }
        }
        finally
        {
            slotLock.Release();
        }
    }

    public async Task<Tv4ServiceResult<BookingConfirmDto>> GetSlotForBookingAsync(int maLichRanh, CancellationToken ct = default)
    {
        var slot = await db.LichRanhGiaoViens
            .AsNoTracking()
            .Include(x => x.MonHoc)
            .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .FirstOrDefaultAsync(x => x.MaLichRanh == maLichRanh, ct);

        if (slot == null)
            return Tv4ServiceResult<BookingConfirmDto>.Fail("Không tìm thấy khung giờ học.", 404);
        if (slot.TrangThai != TrangThaiLichRanh.Trong)
            return Tv4ServiceResult<BookingConfirmDto>.Fail("Khung giờ này đã có người đặt hoặc đã đóng.", 409);
        if (AsUtc(slot.ThoiGianBatDau) <= DateTime.UtcNow)
            return Tv4ServiceResult<BookingConfirmDto>.Fail("Không thể đặt khung giờ đã qua thời điểm bắt đầu.", 400);
        if (slot.MonHoc == null || !slot.MonHoc.TrangThai)
            return Tv4ServiceResult<BookingConfirmDto>.Fail("Môn học của khung giờ này hiện đã tạm ngưng.", 400);
        if (!await eligibilityService.CanTeachAsync(slot.MaHoSoGiaoVien, slot.MaMonHoc, ct))
            return Tv4ServiceResult<BookingConfirmDto>.Fail("Giáo viên hiện không đủ điều kiện nhận lớp môn này.", 400);

        var policy = await db.ChinhSachHuys
            .AsNoTracking()
            .Where(x => x.TrangThai)
            .OrderByDescending(x => x.HieuLucTu)
            .FirstOrDefaultAsync(ct);

        var policyDto = policy != null
            ? new CancelPolicyDto(policy.MaChinhSachHuy, policy.TenChinhSach, policy.SoGioTruocBuoiHoc, policy.TiLeHoanTien, policy.MoTa, AsUtc(policy.HieuLucTu), policy.TrangThai)
            : new CancelPolicyDto(0, "Hủy trước 48 giờ hoàn 100%", 48, 1.0, "Hoàn 100% học phí khi hủy trước buổi học tối thiểu 48 giờ.", DateTime.UtcNow, true);

        return Tv4ServiceResult<BookingConfirmDto>.Ok(new BookingConfirmDto(MapSlot(slot), policyDto));
    }

    public async Task<Tv4ServiceResult<BookingDto>> BookSlotAsync(int maHoSoHocSinh, CreateBookingRequest request, CancellationToken ct = default)
    {
        var studentLock = TutoringConcurrencyLocks.GetStudentLock(maHoSoHocSinh);
        await studentLock.WaitAsync(ct);
        try
        {
            var slotLock = GetSlotLock(request.MaLichRanh);
            await slotLock.WaitAsync(ct);
            try
            {
                var student = await db.HoSoHocSinhs
                    .Include(x => x.NguoiDung)
                    .FirstOrDefaultAsync(x => x.MaHoSoHocSinh == maHoSoHocSinh, ct);
                if (student == null)
                    return Tv4ServiceResult<BookingDto>.Fail("Không tìm thấy hồ sơ học sinh.", 404);

                var slot = await db.LichRanhGiaoViens
                    .Include(x => x.MonHoc)
                    .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
                    .FirstOrDefaultAsync(x => x.MaLichRanh == request.MaLichRanh, ct);

                if (slot == null)
                    return Tv4ServiceResult<BookingDto>.Fail("Không tìm thấy khung giờ cần đặt.", 404);

                if (slot.HoSoGiaoVien?.MaNguoiDung == student.MaNguoiDung)
                    return Tv4ServiceResult<BookingDto>.Fail("Bạn không thể tự đặt lịch học 1-1 của chính mình.", 400);

                if (slot.TrangThai != TrangThaiLichRanh.Trong || await db.DatLichs.AnyAsync(d => d.MaLichRanh == slot.MaLichRanh, ct))
                    return Tv4ServiceResult<BookingDto>.Fail("Rất tiếc, khung giờ này đã được học sinh khác đặt trước.", 409);

                if (AsUtc(slot.ThoiGianBatDau) <= DateTime.UtcNow)
                    return Tv4ServiceResult<BookingDto>.Fail("Không thể đặt khung giờ đã qua thời điểm bắt đầu.", 400);

                if (slot.MonHoc == null || !slot.MonHoc.TrangThai)
                    return Tv4ServiceResult<BookingDto>.Fail("Môn học của khung giờ này hiện đã tạm ngưng.", 400);

                var hasStudentOverlap = await db.DatLichs.AnyAsync(d =>
                    d.MaHoSoHocSinh == maHoSoHocSinh &&
                    d.TrangThai != TrangThaiDatLich.DaHuy &&
                    d.TrangThai != TrangThaiDatLich.HoanThanh &&
                    d.LichRanhGiaoVien != null &&
                    d.LichRanhGiaoVien.ThoiGianBatDau < slot.ThoiGianKetThuc &&
                    d.LichRanhGiaoVien.ThoiGianKetThuc > slot.ThoiGianBatDau, ct);
                if (hasStudentOverlap)
                    return Tv4ServiceResult<BookingDto>.Fail("Bạn đã có một lịch học khác trùng với khung giờ này.", 409);

                if (!await eligibilityService.CanTeachAsync(slot.MaHoSoGiaoVien, slot.MaMonHoc, ct))
                    return Tv4ServiceResult<BookingDto>.Fail("Giáo viên hiện không đủ điều kiện nhận lớp môn này.", 400);

                if (slot.RowVersion is { Length: > 0 } && string.IsNullOrWhiteSpace(request.RowVersionBase64))
                    return Tv4ServiceResult<BookingDto>.Fail("Thiếu thông tin đồng bộ khung giờ. Vui lòng tải lại trang.", 400);

                if (!string.IsNullOrWhiteSpace(request.RowVersionBase64))
                {
                    byte[] providedVersion;
                    try { providedVersion = Convert.FromBase64String(request.RowVersionBase64); }
                    catch { return Tv4ServiceResult<BookingDto>.Fail("Mã đồng bộ khung giờ không hợp lệ.", 400); }

                    if (slot.RowVersion is { Length: > 0 } && !slot.RowVersion.SequenceEqual(providedVersion))
                        return Tv4ServiceResult<BookingDto>.Fail("Khung giờ vừa được đặt hoặc thay đổi bởi người khác. Vui lòng chọn ca khác.", 409);

                    if (db.Database.IsRelational())
                        db.Entry(slot).Property(x => x.RowVersion).OriginalValue = providedVersion;
                }

                var activePolicy = await db.ChinhSachHuys
                    .Where(x => x.TrangThai)
                    .OrderByDescending(x => x.HieuLucTu)
                    .FirstOrDefaultAsync(ct);

                await using var tx = db.Database.IsRelational()
                    ? await db.Database.BeginTransactionAsync(ct)
                    : null;

                DatLich? datLich = null;
                PhienHoc1V1? session = null;
                bool bookingSaved = false;
                bool escrowCreated = false;

                try
                {
                    // Khóa slot bằng Optimistic Concurrency (RowVersion)
                    slot.TrangThai = TrangThaiLichRanh.DaDat;
                    if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();

                    datLich = new DatLich
                    {
                        MaHoSoHocSinh = maHoSoHocSinh,
                        MaLichRanh = slot.MaLichRanh,
                        MaChinhSachHuy = activePolicy?.MaChinhSachHuy,
                        ThoiGianDat = DateTime.UtcNow,
                        GiaTien = slot.GiaTien,
                        TrangThai = TrangThaiDatLich.DaDat
                    };
                    db.DatLichs.Add(datLich);
                    await db.SaveChangesAsync(ct);
                    bookingSaved = true;

                    // Gọi IWalletService tạm giữ học phí (dùng chung transaction hiện tại nếu có)
                    var escrowResult = await walletService.TamGiuTienDatLichAsync(maHoSoHocSinh, datLich.MaDatLich, slot.GiaTien, ct);
                    if (!escrowResult.Success)
                    {
                        if (tx != null)
                            await tx.RollbackAsync(ct);
                        else
                            await RollbackInMemoryBookingAsync(slot, datLich, session, bookingSaved, escrowCreated);

                        return Tv4ServiceResult<BookingDto>.Fail(escrowResult.Message, 400);
                    }
                    escrowCreated = true;

                    var roomCode = $"DONET-{datLich.MaDatLich}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
                    session = new PhienHoc1V1
                    {
                        MaDatLich = datLich.MaDatLich,
                        MaPhong = roomCode,
                        LinkPhongHoc = string.Empty,
                        TrangThai = TrangThaiPhienHoc.ChuaDienRa,
                        DaHoanThanhNghiemThu = false
                    };
                    db.PhienHoc1V1s.Add(session);
                    await db.SaveChangesAsync(ct);

                    session.LinkPhongHoc = $"/Classroom/Room/{session.MaPhienHoc}";
                    await db.SaveChangesAsync(ct);

                    if (tx != null) await tx.CommitAsync(ct);

                    // Thông báo tới cả Học sinh và Giáo viên
                    var teacherUserId = slot.HoSoGiaoVien?.MaNguoiDung ?? 0;
                    var subjectName = slot.MonHoc?.TenMonHoc ?? "môn học";
                    var vnStart = slot.ThoiGianBatDau.AddHours(7);
                    var buoiStart = BuoiTrongNgay(vnStart);
                    await SafeNotifyAsync(student.MaNguoiDung,
                        "Đặt lịch gia sư 1-1 thành công",
                        $"Bạn đã đặt buổi học {subjectName} với {slot.HoSoGiaoVien?.NguoiDung?.HoTen} vào {vnStart:dd/MM/yyyy} · {buoiStart} {vnStart:HH:mm}. Học phí {slot.GiaTien:N0}đ đang được hệ thống giữ hộ an toàn.");
                    if (teacherUserId > 0)
                    {
                        await SafeNotifyAsync(teacherUserId,
                            "Có học sinh mới đặt lịch 1-1",
                            $"Học sinh {student.NguoiDung?.HoTen} vừa đặt ca dạy {subjectName} vào {vnStart:dd/MM/yyyy} · {buoiStart} {vnStart:HH:mm} (Mã phòng: {roomCode}).");
                    }

                    var loaded = await db.DatLichs
                        .AsNoTracking()
                        .Include(x => x.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
                        .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
                        .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
                        .Include(x => x.ChinhSachHuy)
                        .Include(x => x.PhienHoc1V1)
                        .Include(x => x.YeuCauHuyBuoi)
                        .Include(x => x.DanhGia)
                        .FirstAsync(x => x.MaDatLich == datLich.MaDatLich, ct);

                    return Tv4ServiceResult<BookingDto>.Ok(MapBooking(loaded), "Đặt lịch học 1-1 và tạm giữ học phí thành công!", 201);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (tx != null) await tx.RollbackAsync(ct);
                    else if (datLich != null) await RollbackInMemoryBookingAsync(slot, datLich, session, bookingSaved, escrowCreated);

                    var isSlotConcurrency = !bookingSaved || ex.Entries.Any(e => e.Entity is LichRanhGiaoVien);
                    return Tv4ServiceResult<BookingDto>.Fail(
                        isSlotConcurrency
                            ? "Khung giờ này vừa được học sinh khác đặt trước trong tích tắc. Vui lòng chọn ca khác."
                            : "Ví tiền đang có giao dịch xử lý đồng thời. Vui lòng thử đặt lịch lại sau vài giây.",
                        409);
                }
                catch (DbUpdateException ex)
                {
                    if (tx != null) await tx.RollbackAsync(ct);
                    else if (datLich != null) await RollbackInMemoryBookingAsync(slot, datLich, session, bookingSaved, escrowCreated);
                    logger.LogWarning(ex, "Xung đột khi đặt lịch MaLichRanh={SlotId}", request.MaLichRanh);
                    return Tv4ServiceResult<BookingDto>.Fail("Khung giờ này đã có lượt đặt lịch trước đó.", 409);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (tx != null) await tx.RollbackAsync(ct);
                    else if (datLich != null) await RollbackInMemoryBookingAsync(slot, datLich, session, bookingSaved, escrowCreated);
                    logger.LogError(ex, "Lỗi khi đặt lịch MaLichRanh={SlotId}", request.MaLichRanh);
                    return Tv4ServiceResult<BookingDto>.Fail("Không thể hoàn tất đặt lịch học lúc này. Vui lòng thử lại.", 500);
                }
            }
            finally
            {
                slotLock.Release();
            }
        }
        finally
        {
            studentLock.Release();
        }
    }

    private async Task RollbackInMemoryBookingAsync(
        LichRanhGiaoVien slot,
        DatLich datLich,
        PhienHoc1V1? session,
        bool bookingSaved,
        bool escrowCreated)
    {
        try
        {
            if (session != null)
            {
                var sessionEntry = db.Entry(session);
                if (sessionEntry.State == EntityState.Added)
                    sessionEntry.State = EntityState.Detached;
                else if (sessionEntry.State != EntityState.Detached)
                    db.PhienHoc1V1s.Remove(session);
            }

            if (escrowCreated)
            {
                var escrow = await db.KhoanTamGius.FirstOrDefaultAsync(k => k.MaDatLich == datLich.MaDatLich);
                if (escrow != null && !escrow.DaGiaiPhong)
                {
                    var studentUserId = await db.HoSoHocSinhs
                        .Where(h => h.MaHoSoHocSinh == datLich.MaHoSoHocSinh)
                        .Select(h => h.MaNguoiDung)
                        .FirstOrDefaultAsync();
                    var wallet = studentUserId > 0
                        ? await db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == studentUserId)
                        : null;

                    if (wallet != null)
                    {
                        wallet.SoDuKhaDung += escrow.SoTien;
                        wallet.SoDuDongBang = Math.Max(0, wallet.SoDuDongBang - escrow.SoTien);
                        wallet.NgayCapNhat = DateTime.UtcNow;

                        var tag = $"[DatLich:#{datLich.MaDatLich}]";
                        var ledgers = await db.GiaoDichVis
                            .Where(g => g.MaViTien == wallet.MaViTien &&
                                        g.LoaiGiaoDich == LoaiGiaoDichVi.TamGiuDatLich &&
                                        g.MoTa != null && g.MoTa.Contains(tag))
                            .ToListAsync();
                        if (ledgers.Count > 0)
                            db.GiaoDichVis.RemoveRange(ledgers);
                    }

                    db.KhoanTamGius.Remove(escrow);
                }
            }

            if (bookingSaved)
            {
                var bookingEntry = db.Entry(datLich);
                if (bookingEntry.State != EntityState.Detached)
                    db.DatLichs.Remove(datLich);
            }
            else if (db.Entry(datLich).State == EntityState.Added)
            {
                db.Entry(datLich).State = EntityState.Detached;
            }

            slot.TrangThai = TrangThaiLichRanh.Trong;
            slot.RowVersion = NextRowVersion();

            await db.SaveChangesAsync();
        }
        catch (Exception rollbackEx)
        {
            logger.LogError(rollbackEx, "Lỗi rollback đặt lịch tạm cho MaLichRanh={SlotId}", slot.MaLichRanh);
            db.ChangeTracker.Clear();
        }
    }

    public async Task<List<BookingDto>> GetMyBookingsAsync(int maNguoiDung, string role, CancellationToken ct = default)
    {
        var query = db.DatLichs
            .AsNoTracking()
            .Include(x => x.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(x => x.ChinhSachHuy)
            .Include(x => x.PhienHoc1V1)
            .Include(x => x.YeuCauHuyBuoi)
            .Include(x => x.DanhGia)
            .AsQueryable();

        if (role == Tv1Roles.Student)
            query = query.Where(x => x.HoSoHocSinh!.MaNguoiDung == maNguoiDung);
        else if (role == Tv1Roles.Teacher)
            query = query.Where(x => x.LichRanhGiaoVien!.HoSoGiaoVien!.MaNguoiDung == maNguoiDung);
        else
            return [];

        var items = await query.OrderByDescending(x => x.ThoiGianDat).ToListAsync(ct);
        return items.Select(MapBooking).ToList();
    }

    public async Task<List<SessionDto>> GetMySessionsAsync(int maNguoiDung, string role, CancellationToken ct = default)
    {
        var query = db.PhienHoc1V1s
            .AsNoTracking()
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .Where(p => p.DatLich != null && p.DatLich.TrangThai != TrangThaiDatLich.DaHuy);

        if (role == Tv1Roles.Student)
            query = query.Where(p => p.DatLich!.HoSoHocSinh!.MaNguoiDung == maNguoiDung);
        else if (role == Tv1Roles.Teacher)
            query = query.Where(p => p.DatLich!.LichRanhGiaoVien!.HoSoGiaoVien!.MaNguoiDung == maNguoiDung);
        else
            return [];

        var items = await query.OrderByDescending(p => p.DatLich!.LichRanhGiaoVien!.ThoiGianBatDau).ToListAsync(ct);
        var activeRate = await GetActiveCommissionRateAsync(ct);
        return items.Select(p => MapSession(p, activeRate)).ToList();
    }

    public async Task<List<SlotDto>> GetAdminSlotsAsync(
        int? teacherId = null,
        int? subjectId = null,
        string? status = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var query = db.LichRanhGiaoViens
            .AsNoTracking()
            .Include(x => x.MonHoc)
            .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(x => x.DatLichs).ThenInclude(d => d.HoSoHocSinh).ThenInclude(hs => hs!.NguoiDung)
            .Include(x => x.DatLichs).ThenInclude(d => d.PhienHoc1V1)
            .Include(x => x.DatLichs).ThenInclude(d => d.YeuCauHuyBuoi)
            .AsQueryable();

        if (teacherId.HasValue)
            query = query.Where(x => x.MaHoSoGiaoVien == teacherId.Value);
        if (subjectId.HasValue)
            query = query.Where(x => x.MaMonHoc == subjectId.Value);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TrangThaiLichRanh>(status.Trim(), true, out var statusEnum))
            query = query.Where(x => x.TrangThai == statusEnum);
        if (fromUtc.HasValue)
        {
            var from = ToUtcFilter(fromUtc.Value);
            query = query.Where(x => x.ThoiGianBatDau >= from);
        }
        if (toUtc.HasValue)
        {
            var to = ToUtcFilter(toUtc.Value);
            query = query.Where(x => x.ThoiGianBatDau <= to);
        }

        var slots = await query
            .OrderByDescending(x => x.ThoiGianBatDau)
            .ToListAsync(ct);

        return slots.Select(s =>
        {
            var bookedStudent = s.DatLichs.FirstOrDefault()?.HoSoHocSinh?.NguoiDung?.HoTen;
            return MapSlot(s, bookedStudent);
        }).ToList();
    }

    public async Task<List<BookingDto>> GetAdminBookingsAsync(
        int? teacherId = null,
        int? studentId = null,
        string? status = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var query = db.DatLichs
            .AsNoTracking()
            .Include(x => x.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(x => x.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(x => x.ChinhSachHuy)
            .Include(x => x.PhienHoc1V1)
            .Include(x => x.YeuCauHuyBuoi)
            .Include(x => x.DanhGia)
            .AsQueryable();

        if (teacherId.HasValue)
            query = query.Where(x => x.LichRanhGiaoVien != null && x.LichRanhGiaoVien.MaHoSoGiaoVien == teacherId.Value);
        if (studentId.HasValue)
            query = query.Where(x => x.MaHoSoHocSinh == studentId.Value);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TrangThaiDatLich>(status.Trim(), true, out var statusEnum))
            query = query.Where(x => x.TrangThai == statusEnum);
        if (fromUtc.HasValue)
        {
            var from = ToUtcFilter(fromUtc.Value);
            query = query.Where(x => x.LichRanhGiaoVien != null ? x.LichRanhGiaoVien.ThoiGianBatDau >= from : x.ThoiGianDat >= from);
        }
        if (toUtc.HasValue)
        {
            var to = ToUtcFilter(toUtc.Value);
            query = query.Where(x => x.LichRanhGiaoVien != null ? x.LichRanhGiaoVien.ThoiGianBatDau <= to : x.ThoiGianDat <= to);
        }

        var items = await query
            .OrderByDescending(x => x.ThoiGianDat)
            .ToListAsync(ct);

        return items.Select(MapBooking).ToList();
    }

    public async Task<List<SessionDto>> GetAdminSessionsAsync(
        int? maDatLich = null,
        int? teacherId = null,
        int? studentId = null,
        string? status = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var query = db.PhienHoc1V1s
            .AsNoTracking()
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .Where(p => p.DatLich != null);

        if (maDatLich.HasValue)
            query = query.Where(p => p.MaDatLich == maDatLich.Value);
        if (teacherId.HasValue)
            query = query.Where(p => p.DatLich!.LichRanhGiaoVien != null && p.DatLich.LichRanhGiaoVien.MaHoSoGiaoVien == teacherId.Value);
        if (studentId.HasValue)
            query = query.Where(p => p.DatLich!.MaHoSoHocSinh == studentId.Value);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TrangThaiPhienHoc>(status.Trim(), true, out var statusEnum))
            query = query.Where(p => p.TrangThai == statusEnum);
        if (fromUtc.HasValue)
        {
            var from = ToUtcFilter(fromUtc.Value);
            query = query.Where(p => p.DatLich!.LichRanhGiaoVien != null && p.DatLich.LichRanhGiaoVien.ThoiGianBatDau >= from);
        }
        if (toUtc.HasValue)
        {
            var to = ToUtcFilter(toUtc.Value);
            query = query.Where(p => p.DatLich!.LichRanhGiaoVien != null && p.DatLich.LichRanhGiaoVien.ThoiGianBatDau <= to);
        }

        var items = await query
            .OrderByDescending(p => p.DatLich!.LichRanhGiaoVien != null ? p.DatLich.LichRanhGiaoVien.ThoiGianBatDau : p.DatLich.ThoiGianDat)
            .ToListAsync(ct);

        var activeRate = await GetActiveCommissionRateAsync(ct);
        return items.Select(p => MapSession(p, activeRate)).ToList();
    }

    public async Task<Tv4ServiceResult<SessionDto>> GetSessionByIdAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default)
    {
        var session = await db.PhienHoc1V1s
            .AsNoTracking()
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == maPhienHoc, ct);

        if (session?.DatLich == null)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

        var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
        var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
        if (!isStudent && !isTeacher && role != Tv1Roles.Admin)
            return Tv4ServiceResult<SessionDto>.Fail("Bạn không thuộc phiên học 1-1 này.", 403);

        var isAdminManualCancel = session.DatLich.YeuCauHuyBuoi != null
            && session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.DaDuyet
            && session.DatLich.YeuCauHuyBuoi.NguoiDuyet.HasValue;
        var isViewableClosedAbsence = session.TrangThai == TrangThaiPhienHoc.VangMat && !isAdminManualCancel;

        if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy && role != Tv1Roles.Admin && !isViewableClosedAbsence)
        {
            var reason = StripSystemTags(session.GhiChuBuoiHoc);
            var msg = string.IsNullOrWhiteSpace(reason)
                ? "Buổi học này đã bị hủy, phòng học không còn hiệu lực."
                : reason;
            return Tv4ServiceResult<SessionDto>.Fail(msg, 400);
        }

        var activeRate = await GetActiveCommissionRateAsync(ct);
        return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate));
    }

    public async Task<Tv4ServiceResult<SessionDto>> JoinSessionAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default)
    {
        var maDatLich = await GetBookingIdBySessionAsync(maPhienHoc, ct);
        if (!maDatLich.HasValue)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

        var gate = TutoringConcurrencyLocks.GetBookingLock(maDatLich.Value);
        await gate.WaitAsync(ct);
        try
        {
            var session = await LoadSessionForProcessingAsync(maPhienHoc, ct);

            if (session?.DatLich == null)
                return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);
            if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
            {
                var reason = StripSystemTags(session.GhiChuBuoiHoc);
                return Tv4ServiceResult<SessionDto>.Fail(
                    string.IsNullOrWhiteSpace(reason) ? "Buổi học này đã bị hủy, không thể vào phòng." : reason,
                    400);
            }

            var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
            var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
            if (!isStudent && !isTeacher && role != Tv1Roles.Admin)
                return Tv4ServiceResult<SessionDto>.Fail("Bạn không thuộc phiên học 1-1 này.", 403);

            if (role == Tv1Roles.Admin && !isStudent && !isTeacher)
                return Tv4ServiceResult<SessionDto>.Fail("Tài khoản Admin chỉ có quyền xem thông tin phòng học, không tham gia điểm danh.", 403);

            var studentUserIdCheck = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
            if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.ChoDuyet)
            {
                // CRITICAL-3: Nếu học sinh gửi yêu cầu hủy sát giờ, không khóa giáo viên ngoài phòng để tránh HS trục lợi hoàn 100%
                var allowTeacherJoinDespiteStudentCancel =
                    isTeacher && !isStudent &&
                    studentUserIdCheck > 0 &&
                    session.DatLich.YeuCauHuyBuoi.MaNguoiDungHuy == studentUserIdCheck;

                if (!allowTeacherJoinDespiteStudentCancel)
                {
                    return Tv4ServiceResult<SessionDto>.Fail(
                        "Buổi học đang có yêu cầu hủy chờ Quản trị viên xét duyệt, tạm thời không thể vào phòng.",
                        409);
                }
            }

            if (session.DaHoanThanhNghiemThu)
            {
                var completedRate = await GetActiveCommissionRateAsync(ct);
                return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, completedRate), "Buổi học này đã hoàn thành.");
            }

            var now = DateTime.UtcNow;
            var slot = session.DatLich.LichRanhGiaoVien;
            if (slot != null)
            {
                if (now < AsUtc(slot.ThoiGianBatDau).AddMinutes(-15))
                    return Tv4ServiceResult<SessionDto>.Fail("Phòng học chỉ mở điểm danh trước giờ bắt đầu 15 phút.", 400);
                if (now > AsUtc(slot.ThoiGianKetThuc).AddHours(2))
                    return Tv4ServiceResult<SessionDto>.Fail("Buổi học đã quá thời gian diễn ra.", 400);
            }

            await TryPromoteExpiredUnloadAsync(session, now, ct);

            if (session.DatLich.YeuCauHuyBuoi == null || session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi)
            {
                var noShow = await EvaluateInitial15MinNoShowForSessionAsync(session, now, ct);
                if (noShow.Handled)
                    return Tv4ServiceResult<SessionDto>.Fail(noShow.Message ?? "Buổi học đã đóng do quá hạn điểm danh 15 phút đầu giờ.", 409);
            }

            var state = ParseSystemState(session.GhiChuBuoiHoc);
            bool hadSignificantLeave = false;

            if (slot != null && (session.DatLich.YeuCauHuyBuoi == null || session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi))
            {
                var preRejoinSettlement = EvaluateLeaveSettlementCandidate(session, state, now, forBackgroundJob: false);
                if (preRejoinSettlement.Kind == LeaveSettlementKind.BothLeft)
                {
                    var bothClosed = await AutoCloseBothLeftViolationInternalAsync(session.MaPhienHoc, ct);
                    if (bothClosed)
                    {
                        return Tv4ServiceResult<SessionDto>.Fail(
                            $"Cả giáo viên và học sinh đều đã rời phòng quá {MaxTemporaryLeaveMinutes} phút (hoặc không quay lại trước khi hết giờ). Hệ thống đã tự động đóng ca học và hoàn 100% học phí cho học sinh.",
                            409);
                    }
                }
            }

            if (isTeacher)
            {
                if (state.TeacherLeaveUtc.HasValue)
                {
                    var startUtc = slot != null ? AsUtc(slot.ThoiGianBatDau) : (DateTime?)null;
                    var endUtc = slot != null ? AsUtc(slot.ThoiGianKetThuc) : (DateTime?)null;
                    var gvLeftUtc = AsUtc(state.TeacherLeaveUtc.Value);
                    var effectiveLeaveStart = (startUtc.HasValue && gvLeftUtc < startUtc.Value) ? startUtc.Value : gvLeftUtc;
                    var elapsedLeaveSec = Math.Max(0, (int)Math.Floor((now - effectiveLeaveStart).TotalSeconds));
                    var totalLeaveSec = state.TeacherLeaveAccumulatedSeconds + elapsedLeaveSec;
                    var requiredAt = (startUtc.HasValue && endUtc.HasValue)
                        ? GetRequiredCompletionUtc(startUtc.Value, endUtc.Value)
                        : (DateTime?)null;
                    var leftBeforeRequired = !requiredAt.HasValue || gvLeftUtc < requiredAt.Value;
                    var studentLeftEarlier = state.StudentLeaveUtc.HasValue && AsUtc(state.StudentLeaveUtc.Value) <= gvLeftUtc;
                    var returnedAfterEnd = endUtc.HasValue && now >= endUtc.Value;

                    if (leftBeforeRequired && !studentLeftEarlier &&
                        (totalLeaveSec >= MaxTemporaryLeaveSeconds || returnedAfterEnd))
                    {
                        var violated = await AutoRefundTeacherLeaveViolationInternalAsync(
                            session.MaPhienHoc,
                            gvLeftUtc,
                            ct,
                            bypassLeaveDurationCheck: returnedAfterEnd);
                        if (violated)
                        {
                            return Tv4ServiceResult<SessionDto>.Fail(
                                $"Bạn đã rời phòng dạy quá {MaxTemporaryLeaveMinutes} phút (hoặc không quay lại trước khi hết giờ học). Hệ thống đã tự động đóng ca học, ghi nhận giáo viên vi phạm và hoàn tiền cho học sinh theo quy định.",
                                409);
                        }
                    }

                    state = state with
                    {
                        TeacherLeaveAccumulatedSeconds = leftBeforeRequired
                            ? Math.Min(3600, totalLeaveSec)
                            : state.TeacherLeaveAccumulatedSeconds
                    };
                    hadSignificantLeave = true;
                }
                else if (state.TeacherAbsent || (state.TeacherUnloadUtc.HasValue && (now - state.TeacherUnloadUtc.Value).TotalSeconds >= UnloadGraceSeconds))
                {
                    hadSignificantLeave = true;
                }

                state = state with
                {
                    TeacherLeaveUtc = null,
                    TeacherUnloadUtc = null,
                    TeacherAbsent = false,
                    TeacherAliveUtc = now
                };
                session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
            }

            if (isStudent)
            {
                if (state.StudentLeaveUtc.HasValue)
                {
                    var startUtc = slot != null ? AsUtc(slot.ThoiGianBatDau) : (DateTime?)null;
                    var endUtc = slot != null ? AsUtc(slot.ThoiGianKetThuc) : (DateTime?)null;
                    var hsLeftUtc = AsUtc(state.StudentLeaveUtc.Value);
                    var effectiveLeaveStart = (startUtc.HasValue && hsLeftUtc < startUtc.Value) ? startUtc.Value : hsLeftUtc;
                    var elapsedLeaveSec = Math.Max(0, (int)Math.Floor((now - effectiveLeaveStart).TotalSeconds));
                    var totalLeaveSec = state.StudentLeaveAccumulatedSeconds + elapsedLeaveSec;
                    var requiredAt = (startUtc.HasValue && endUtc.HasValue)
                        ? GetRequiredCompletionUtc(startUtc.Value, endUtc.Value)
                        : (DateTime?)null;
                    var leftBeforeRequired = !requiredAt.HasValue || hsLeftUtc < requiredAt.Value;

                    if (leftBeforeRequired &&
                        (!startUtc.HasValue || now >= startUtc.Value.AddMinutes(MaxTemporaryLeaveMinutes)) &&
                        totalLeaveSec >= MaxTemporaryLeaveSeconds)
                    {
                        if (session.GioVaoGiaoVien.HasValue && !state.TeacherLeaveUtc.HasValue && !state.TeacherAbsent)
                        {
                            var settleRes = await CompleteSessionInternalAsync(
                                session,
                                new CompleteSessionRequest($"Tự động kết thúc do học sinh rời phòng học quá {MaxTemporaryLeaveMinutes} phút."),
                                ct,
                                markStudentDropped: true);
                            if (!settleRes.Success)
                                return Tv4ServiceResult<SessionDto>.Fail(settleRes.Message, settleRes.StatusCode);

                            return Tv4ServiceResult<SessionDto>.Fail(
                                $"Bạn đã rời phòng học quá {MaxTemporaryLeaveMinutes} phút. Hệ thống đã tự động kết thúc buổi học và chuyển học phí cho giáo viên theo quy định.",
                                409);
                        }
                    }

                    state = state with
                    {
                        StudentLeaveAccumulatedSeconds = leftBeforeRequired
                            ? Math.Min(3600, totalLeaveSec)
                            : state.StudentLeaveAccumulatedSeconds
                    };
                    hadSignificantLeave = true;
                }
                else if (state.StudentAbsent || (state.StudentUnloadUtc.HasValue && (now - state.StudentUnloadUtc.Value).TotalSeconds >= UnloadGraceSeconds))
                {
                    hadSignificantLeave = true;
                }

                state = state with
                {
                    StudentLeaveUtc = null,
                    StudentUnloadUtc = null,
                    StudentAbsent = false,
                    StudentAliveUtc = now
                };
                session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
            }

            var isFirstStudentJoin = isStudent && session.GioVaoHocSinh == null;
            var isFirstTeacherJoin = isTeacher && session.GioVaoGiaoVien == null;

            if (isFirstStudentJoin) session.GioVaoHocSinh = now;
            if (isFirstTeacherJoin) session.GioVaoGiaoVien = now;
            session.ThoiGianVaoThucTe ??= now;

            session.TrangThai = TrangThaiPhienHoc.DangDienRa;
            session.DatLich.TrangThai = TrangThaiDatLich.DangDienRa;
            if (slot != null)
            {
                slot.TrangThai = TrangThaiLichRanh.DangHoc;
                if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
            }

            await db.SaveChangesAsync(ct);

            var studentUserId = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
            var teacherUserId = slot?.HoSoGiaoVien?.MaNguoiDung ?? 0;

            if (isStudent && !isTeacher && (isFirstStudentJoin || hadSignificantLeave) && teacherUserId > 0)
            {
                await SafeNotifyAsync(teacherUserId,
                    isFirstStudentJoin ? "Học sinh đã vào phòng học 1-1" : "Học sinh đã quay lại phòng học 1-1",
                    isFirstStudentJoin
                        ? $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} đã vào phòng học #{session.MaPhong}."
                        : $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} đã quay lại phòng học #{session.MaPhong}.");
            }
            else if (isTeacher && !isStudent && (isFirstTeacherJoin || hadSignificantLeave) && studentUserId > 0)
            {
                await SafeNotifyAsync(studentUserId,
                    isFirstTeacherJoin ? "Giáo viên đã vào phòng dạy 1-1" : "Giáo viên đã quay lại phòng dạy 1-1",
                    isFirstTeacherJoin
                        ? $"Giáo viên {slot?.HoSoGiaoVien?.NguoiDung?.HoTen} đã vào phòng dạy #{session.MaPhong}."
                        : $"Giáo viên {slot?.HoSoGiaoVien?.NguoiDung?.HoTen} đã quay lại phòng dạy #{session.MaPhong}.");
            }

            var activeRate = await GetActiveCommissionRateAsync(ct);
            return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Đã ghi nhận giờ vào phòng học trực tuyến.");
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<Tv4ServiceResult<SessionDto>> LeaveSessionAsync(int maNguoiDung, string role, int maPhienHoc, bool isExplicitExit = true, CancellationToken ct = default)
    {
        var maDatLich = await GetBookingIdBySessionAsync(maPhienHoc, ct);
        if (!maDatLich.HasValue)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

        var gate = TutoringConcurrencyLocks.GetBookingLock(maDatLich.Value);
        await gate.WaitAsync(ct);
        try
        {
            var session = await LoadSessionForProcessingAsync(maPhienHoc, ct);

            if (session?.DatLich == null)
                return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

            var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
            var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
            if ((!isStudent && !isTeacher) || (isStudent && isTeacher))
                return Tv4ServiceResult<SessionDto>.Fail("Chỉ học sinh hoặc giáo viên của buổi học mới có quyền sử dụng chức năng rời phòng học.", 403);

            if (session.DaHoanThanhNghiemThu)
                return Tv4ServiceResult<SessionDto>.Fail("Buổi học đã kết thúc hoàn thành, không thể rời phòng.", 409);

            if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
                return Tv4ServiceResult<SessionDto>.Fail("Buổi học đã bị hủy.", 400);

            var now = DateTime.UtcNow;
            var slot = session.DatLich.LichRanhGiaoVien;
            var startUtc = slot != null ? AsUtc(slot.ThoiGianBatDau) : (DateTime?)null;
            var endUtc = slot != null ? AsUtc(slot.ThoiGianKetThuc) : (DateTime?)null;
            var requiredAt = (startUtc.HasValue && endUtc.HasValue)
                ? GetRequiredCompletionUtc(startUtc.Value, endUtc.Value)
                : (DateTime?)null;

            var state = ParseSystemState(session.GhiChuBuoiHoc);
            var activeRate = await GetActiveCommissionRateAsync(ct);

            if (isStudent && !isTeacher)
            {
                if (session.GioVaoHocSinh == null)
                    return Tv4ServiceResult<SessionDto>.Fail("Bạn chưa điểm danh vào phòng học.", 400);

                if (!isExplicitExit)
                {
                    if (state.StudentAliveUtc.HasValue && (now - AsUtc(state.StudentAliveUtc.Value)).TotalSeconds <= 2.5)
                        return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Đã bỏ qua tín hiệu rời trang cũ.");

                    if ((endUtc.HasValue && now >= endUtc.Value) || (requiredAt.HasValue && now >= requiredAt.Value))
                        return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Buổi học đã hết thời lượng dự kiến hoặc đạt ngưỡng hoàn thành.");

                    if (!state.StudentLeaveUtc.HasValue && !state.StudentUnloadUtc.HasValue)
                    {
                        state = state with { StudentUnloadUtc = now };
                        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
                        await db.SaveChangesAsync(ct);
                    }

                    return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Đã ghi nhận tạm mất kết nối.");
                }

                if (startUtc.HasValue && now < startUtc.Value)
                {
                    session.GioVaoHocSinh = null;
                    state = state with
                    {
                        StudentLeaveUtc = null,
                        StudentUnloadUtc = null,
                        StudentAbsent = false,
                        StudentAliveUtc = null,
                        StudentLeaveAccumulatedSeconds = 0
                    };
                    session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);

                    if (session.GioVaoHocSinh == null && session.GioVaoGiaoVien == null && session.DatLich.TrangThai == TrangThaiDatLich.DangDienRa)
                    {
                        session.TrangThai = TrangThaiPhienHoc.ChuaDienRa;
                        session.ThoiGianVaoThucTe = null;
                        session.DatLich.TrangThai = TrangThaiDatLich.DaDat;
                        if (slot != null)
                        {
                            slot.TrangThai = TrangThaiLichRanh.DaDat;
                            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
                        }
                    }

                    await db.SaveChangesAsync(ct);

                    var teacherUserIdWaiting = slot?.HoSoGiaoVien?.MaNguoiDung ?? 0;
                    if (teacherUserIdWaiting > 0)
                    {
                        await SafeNotifyAsync(teacherUserIdWaiting,
                            "Học sinh đã rời phòng chờ trước giờ học",
                            $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} đã rời phòng chờ trước giờ học và tạm hủy trạng thái điểm danh.");
                    }

                    return Tv4ServiceResult<SessionDto>.Ok(
                        MapSession(session, activeRate),
                        "Bạn đã rời phòng chờ trước giờ bắt đầu. Trạng thái điểm danh đã được hủy; hãy vào lại phòng trước giờ học để điểm danh.");
                }

                if (endUtc.HasValue && now >= endUtc.Value)
                    return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Buổi học đã hết thời lượng dự kiến.");

                if (requiredAt.HasValue && now >= requiredAt.Value)
                {
                    if (state.StudentUnloadUtc.HasValue || state.StudentAliveUtc.HasValue)
                    {
                        state = state with { StudentUnloadUtc = null, StudentAliveUtc = null };
                        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
                        await db.SaveChangesAsync(ct);
                    }

                    return Tv4ServiceResult<SessionDto>.Ok(
                        MapSession(session, activeRate),
                        "Buổi học đã đạt tối thiểu 96% thời lượng theo quy định; bạn không bị tính rời phòng bỏ dở.");
                }

                if (!state.StudentLeaveUtc.HasValue)
                {
                    state = state with { StudentLeaveUtc = now, StudentUnloadUtc = null, StudentAliveUtc = null };
                    session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
                    await db.SaveChangesAsync(ct);

                    var teacherUserId = slot?.HoSoGiaoVien?.MaNguoiDung ?? 0;
                    if (teacherUserId > 0)
                    {
                        await SafeNotifyAsync(teacherUserId,
                            "Học sinh đã rời phòng học 1-1",
                            $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} vừa rời phòng học #{session.MaPhong}. Nếu học sinh không quay lại trong tổng tối đa {MaxTemporaryLeaveMinutes} phút, hệ thống sẽ tự động kết thúc buổi học và chuyển học phí cho bạn.");
                    }
                }

                return Tv4ServiceResult<SessionDto>.Ok(
                    MapSession(session, activeRate),
                    $"Đã ghi nhận bạn rời phòng học. Nếu không quay lại trong vòng {MaxTemporaryLeaveMinutes} phút, hệ thống sẽ tự động kết thúc buổi học và chuyển học phí cho giáo viên.");
            }

            if (session.GioVaoGiaoVien == null)
                return Tv4ServiceResult<SessionDto>.Fail("Giáo viên chưa điểm danh vào phòng học.", 400);

            if (!isExplicitExit)
            {
                if (state.TeacherAliveUtc.HasValue && (now - AsUtc(state.TeacherAliveUtc.Value)).TotalSeconds <= 2.5)
                    return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Đã bỏ qua tín hiệu rời trang cũ.");

                if ((endUtc.HasValue && now >= endUtc.Value) || (requiredAt.HasValue && now >= requiredAt.Value))
                    return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Buổi học đã hết thời lượng dự kiến hoặc đạt ngưỡng hoàn thành.");

                if (!state.TeacherLeaveUtc.HasValue && !state.TeacherUnloadUtc.HasValue)
                {
                    state = state with { TeacherUnloadUtc = now };
                    session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
                    await db.SaveChangesAsync(ct);
                }

                return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Đã ghi nhận tạm mất kết nối.");
            }

            if (startUtc.HasValue && now < startUtc.Value)
            {
                session.GioVaoGiaoVien = null;
                state = state with
                {
                    TeacherLeaveUtc = null,
                    TeacherUnloadUtc = null,
                    TeacherAbsent = false,
                    TeacherAliveUtc = null,
                    TeacherLeaveAccumulatedSeconds = 0
                };
                session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);

                if (session.GioVaoHocSinh == null && session.GioVaoGiaoVien == null && session.DatLich.TrangThai == TrangThaiDatLich.DangDienRa)
                {
                    session.TrangThai = TrangThaiPhienHoc.ChuaDienRa;
                    session.ThoiGianVaoThucTe = null;
                    session.DatLich.TrangThai = TrangThaiDatLich.DaDat;
                    if (slot != null)
                    {
                        slot.TrangThai = TrangThaiLichRanh.DaDat;
                        if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
                    }
                }

                await db.SaveChangesAsync(ct);

                var studentUserIdWaiting = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
                if (studentUserIdWaiting > 0)
                {
                    await SafeNotifyAsync(studentUserIdWaiting,
                        "Giáo viên đã rời phòng chờ trước giờ học",
                        $"Giáo viên {slot?.HoSoGiaoVien?.NguoiDung?.HoTen} đã rời phòng chờ trước giờ học và tạm hủy trạng thái điểm danh.");
                }

                return Tv4ServiceResult<SessionDto>.Ok(
                    MapSession(session, activeRate),
                    "Bạn đã rời phòng chờ trước giờ bắt đầu. Trạng thái điểm danh đã được hủy; hãy vào lại phòng trước giờ học để điểm danh.");
            }

            if (endUtc.HasValue && now >= endUtc.Value)
                return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Buổi học đã hết thời lượng dự kiến.");

            if (requiredAt.HasValue && now >= requiredAt.Value)
            {
                if (state.TeacherUnloadUtc.HasValue || state.TeacherAliveUtc.HasValue)
                {
                    state = state with { TeacherUnloadUtc = null, TeacherAliveUtc = null };
                    session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
                    await db.SaveChangesAsync(ct);
                }

                return Tv4ServiceResult<SessionDto>.Ok(
                    MapSession(session, activeRate),
                    "Buổi dạy đã đạt tối thiểu 96% thời lượng theo quy định; bạn không bị tính vi phạm rời phòng.");
            }

            if (!state.TeacherLeaveUtc.HasValue)
            {
                state = state with { TeacherLeaveUtc = now, TeacherUnloadUtc = null, TeacherAliveUtc = null };
                session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
                await db.SaveChangesAsync(ct);

                var studentUserId = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
                if (studentUserId > 0)
                {
                    await SafeNotifyAsync(studentUserId,
                        "Giáo viên tạm rời phòng dạy 1-1",
                        $"Giáo viên {slot?.HoSoGiaoVien?.NguoiDung?.HoTen} vừa tạm rời phòng dạy #{session.MaPhong}. Quy định {MaxTemporaryLeaveMinutes} phút: nếu giáo viên không quay lại trong tổng tối đa {MaxTemporaryLeaveMinutes} phút, hệ thống sẽ tự động hủy ca và hoàn tiền bảo vệ quyền lợi học sinh (100% nếu trước 50% thời lượng, 85% nếu từ 50% thời lượng trở đi).");
                }
            }

            return Tv4ServiceResult<SessionDto>.Ok(
                MapSession(session, activeRate),
                $"Đã ghi nhận bạn tạm rời phòng dạy. Vui lòng quay lại trong vòng {MaxTemporaryLeaveMinutes} phút để tránh bị tính vi phạm và hoàn tiền cho học sinh.");
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<Tv4ServiceResult<SessionDto>> KeepAliveSessionAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default)
    {
        var maDatLich = await GetBookingIdBySessionAsync(maPhienHoc, ct);
        if (!maDatLich.HasValue)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

        var gate = TutoringConcurrencyLocks.GetBookingLock(maDatLich.Value);
        await gate.WaitAsync(ct);
        try
        {
            var session = await LoadSessionForProcessingAsync(maPhienHoc, ct);

            if (session?.DatLich == null)
                return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

            var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
            var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
            if (!isStudent && !isTeacher)
                return Tv4ServiceResult<SessionDto>.Fail("Bạn không thuộc phiên học 1-1 này.", 403);

            if (!session.DaHoanThanhNghiemThu && session.DatLich.TrangThai != TrangThaiDatLich.DaHuy)
            {
                var now = DateTime.UtcNow;
                var state = ParseSystemState(session.GhiChuBuoiHoc);
                var updated = state;
                if (isStudent && !isTeacher)
                {
                    updated = updated with { StudentAliveUtc = now };
                    if (state.StudentUnloadUtc.HasValue && !state.StudentLeaveUtc.HasValue && !state.StudentAbsent)
                        updated = updated with { StudentUnloadUtc = null };
                }
                if (isTeacher && !isStudent)
                {
                    updated = updated with { TeacherAliveUtc = now };
                    if (state.TeacherUnloadUtc.HasValue && !state.TeacherLeaveUtc.HasValue && !state.TeacherAbsent)
                        updated = updated with { TeacherUnloadUtc = null };
                }

                if (!Equals(updated, state))
                {
                    session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, updated);
                    await db.SaveChangesAsync(ct);
                }
            }

            var activeRate = await GetActiveCommissionRateAsync(ct);
            return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate));
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<int> HandleUserLoggedOutAsync(int maNguoiDung, CancellationToken ct = default)
    {
        if (maNguoiDung <= 0) return 0;

        var now = DateTime.UtcNow;
        var windowTo = now.AddMinutes(15);

        // CRIT-5: Chỉ xử lý các phiên chưa hết giờ học (ThoiGianKetThuc > now)
        var candidateSessions = await db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        p.DatLich.LichRanhGiaoVien != null &&
                        p.DatLich.LichRanhGiaoVien.ThoiGianBatDau <= windowTo &&
                        p.DatLich.LichRanhGiaoVien.ThoiGianKetThuc > now &&
                        (p.DatLich.HoSoHocSinh!.MaNguoiDung == maNguoiDung ||
                         p.DatLich.LichRanhGiaoVien.HoSoGiaoVien!.MaNguoiDung == maNguoiDung))
            .Select(p => new { p.MaPhienHoc, p.MaDatLich })
            .ToListAsync(ct);

        var updatedCount = 0;
        foreach (var item in candidateSessions)
        {
            var gate = TutoringConcurrencyLocks.GetBookingLock(item.MaDatLich);
            await gate.WaitAsync(ct);
            try
            {
                var session = await LoadSessionForProcessingAsync(item.MaPhienHoc, ct);
                var booking = session?.DatLich;
                var slot = booking?.LichRanhGiaoVien;
                var checkNow = DateTime.UtcNow;
                if (session == null ||
                    booking == null ||
                    slot == null ||
                    session.DaHoanThanhNghiemThu ||
                    (booking.TrangThai != TrangThaiDatLich.DaDat && booking.TrangThai != TrangThaiDatLich.DangDienRa) ||
                    AsUtc(slot.ThoiGianKetThuc) <= checkNow)
                {
                    continue;
                }

                var isStudent = booking.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
                var isTeacher = slot.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
                if (isStudent && isTeacher) continue;

                var startUtc = AsUtc(slot.ThoiGianBatDau);
                var requiredAt = GetRequiredCompletionUtc(startUtc, slot.ThoiGianKetThuc);
                var state = ParseSystemState(session.GhiChuBuoiHoc);

                if (checkNow < startUtc)
                {
                    if (isStudent && (session.GioVaoHocSinh.HasValue || state.StudentUnloadUtc.HasValue || state.StudentLeaveUtc.HasValue || state.StudentAliveUtc.HasValue || state.StudentAbsent))
                    {
                        session.GioVaoHocSinh = null;
                        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with
                        {
                            StudentLeaveUtc = null,
                            StudentUnloadUtc = null,
                            StudentAbsent = false,
                            StudentAliveUtc = null,
                            StudentLeaveAccumulatedSeconds = 0
                        });
                        if (session.GioVaoHocSinh == null && session.GioVaoGiaoVien == null && booking.TrangThai == TrangThaiDatLich.DangDienRa)
                        {
                            session.TrangThai = TrangThaiPhienHoc.ChuaDienRa;
                            session.ThoiGianVaoThucTe = null;
                            booking.TrangThai = TrangThaiDatLich.DaDat;
                            slot.TrangThai = TrangThaiLichRanh.DaDat;
                            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
                        }

                        await db.SaveChangesAsync(ct);
                        updatedCount++;

                        var teacherUserId = slot.HoSoGiaoVien?.MaNguoiDung ?? 0;
                        if (teacherUserId > 0)
                        {
                            await SafeNotifyAsync(teacherUserId,
                                "Học sinh đã đăng xuất trước giờ học",
                                $"Học sinh {booking.HoSoHocSinh?.NguoiDung?.HoTen} vừa đăng xuất khỏi phòng chờ #{session.MaPhong} trước giờ bắt đầu và tạm hủy trạng thái điểm danh.");
                        }
                    }
                    else if (isTeacher && (session.GioVaoGiaoVien.HasValue || state.TeacherUnloadUtc.HasValue || state.TeacherLeaveUtc.HasValue || state.TeacherAliveUtc.HasValue || state.TeacherAbsent))
                    {
                        session.GioVaoGiaoVien = null;
                        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with
                        {
                            TeacherLeaveUtc = null,
                            TeacherUnloadUtc = null,
                            TeacherAbsent = false,
                            TeacherAliveUtc = null,
                            TeacherLeaveAccumulatedSeconds = 0
                        });
                        if (session.GioVaoHocSinh == null && session.GioVaoGiaoVien == null && booking.TrangThai == TrangThaiDatLich.DangDienRa)
                        {
                            session.TrangThai = TrangThaiPhienHoc.ChuaDienRa;
                            session.ThoiGianVaoThucTe = null;
                            booking.TrangThai = TrangThaiDatLich.DaDat;
                            slot.TrangThai = TrangThaiLichRanh.DaDat;
                            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
                        }

                        await db.SaveChangesAsync(ct);
                        updatedCount++;

                        var studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
                        if (studentUserId > 0)
                        {
                            await SafeNotifyAsync(studentUserId,
                                "Giáo viên đã đăng xuất trước giờ học",
                                $"Giáo viên {slot.HoSoGiaoVien?.NguoiDung?.HoTen} vừa đăng xuất khỏi phòng chờ #{session.MaPhong} trước giờ bắt đầu và tạm hủy trạng thái điểm danh.");
                        }
                    }

                    continue;
                }

                if (isStudent && (session.GioVaoHocSinh.HasValue || state.StudentUnloadUtc.HasValue))
                {
                    if (checkNow >= requiredAt && session.GioVaoHocSinh.HasValue && !state.StudentAbsent)
                    {
                        if (state.StudentUnloadUtc.HasValue)
                        {
                            session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with { StudentUnloadUtc = null });
                            await db.SaveChangesAsync(ct);
                        }
                        continue;
                    }

                    if (!state.StudentAbsent || !state.StudentLeaveUtc.HasValue)
                    {
                        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with
                        {
                            StudentAbsent = true,
                            StudentUnloadUtc = null,
                            StudentLeaveUtc = state.StudentLeaveUtc ?? checkNow
                        });
                        await db.SaveChangesAsync(ct);
                        updatedCount++;

                        var teacherUserId = slot.HoSoGiaoVien?.MaNguoiDung ?? 0;
                        if (teacherUserId > 0)
                        {
                            await SafeNotifyAsync(teacherUserId,
                                "Học sinh đã đăng xuất khi đang trong ca học",
                                $"Học sinh {booking.HoSoHocSinh?.NguoiDung?.HoTen} vừa đăng xuất tài khoản khỏi phòng #{session.MaPhong}. Hệ thống đã ghi nhận vắng mặt và kích hoạt bộ đếm {MaxTemporaryLeaveMinutes} phút.");
                        }
                    }
                }
                else if (isTeacher && (session.GioVaoGiaoVien.HasValue || state.TeacherUnloadUtc.HasValue))
                {
                    if (checkNow >= requiredAt && session.GioVaoGiaoVien.HasValue && !state.TeacherAbsent)
                    {
                        if (state.TeacherUnloadUtc.HasValue)
                        {
                            session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with { TeacherUnloadUtc = null });
                            await db.SaveChangesAsync(ct);
                        }
                        continue;
                    }

                    if (!state.TeacherAbsent || !state.TeacherLeaveUtc.HasValue)
                    {
                        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with
                        {
                            TeacherAbsent = true,
                            TeacherUnloadUtc = null,
                            TeacherLeaveUtc = state.TeacherLeaveUtc ?? checkNow
                        });
                        await db.SaveChangesAsync(ct);
                        updatedCount++;

                        var studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
                        if (studentUserId > 0)
                        {
                            await SafeNotifyAsync(studentUserId,
                                "Giáo viên đã đăng xuất khi đang trong ca dạy",
                                $"Giáo viên {slot.HoSoGiaoVien?.NguoiDung?.HoTen} vừa đăng xuất tài khoản khỏi phòng #{session.MaPhong}. Hệ thống đã ghi nhận vắng mặt và kích hoạt quy định bảo vệ học sinh {MaxTemporaryLeaveMinutes} phút.");
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi cập nhật trạng thái đăng xuất cho phiên học #{SessionId}", item.MaPhienHoc);
                db.ChangeTracker.Clear();
            }
            finally
            {
                gate.Release();
            }
        }

        return updatedCount;
    }

    public async Task<Tv4ServiceResult<SessionDto>> CompleteSessionAsync(int maNguoiDung, string role, int maPhienHoc, CompleteSessionRequest request, CancellationToken ct = default)
    {
        var maDatLich = await GetBookingIdBySessionAsync(maPhienHoc, ct);
        if (!maDatLich.HasValue)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

        var gate = TutoringConcurrencyLocks.GetBookingLock(maDatLich.Value);
        await gate.WaitAsync(ct);
        try
        {
            var session = await LoadSessionForProcessingAsync(maPhienHoc, ct);

            if (session?.DatLich == null)
                return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

            var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
            var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
            if (!isTeacher && !isStudent && role != Tv1Roles.Admin)
                return Tv4ServiceResult<SessionDto>.Fail("Bạn không có quyền kết thúc buổi học này.", 403);

            if (isStudent && !isTeacher && role != Tv1Roles.Admin)
                return Tv4ServiceResult<SessionDto>.Fail("Học sinh không có quyền tự kết thúc buổi học; bạn chỉ có thể tạm rời phòng học.", 403);

            if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
                return Tv4ServiceResult<SessionDto>.Fail("Buổi học đã bị hủy, không thể kết thúc.", 400);

            if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.ChoDuyet)
                return Tv4ServiceResult<SessionDto>.Fail("Buổi học đang có yêu cầu hủy chờ Admin xét duyệt.", 409);

            if (session.DaHoanThanhNghiemThu)
                return Tv4ServiceResult<SessionDto>.Fail("Buổi học này đã được xác nhận hoàn thành trước đó.", 409);

            // MED-3: Chặn cả Admin nếu buổi học ở tương lai chưa bắt đầu
            if (session.DatLich.LichRanhGiaoVien is { } scheduledSlot && DateTime.UtcNow < AsUtc(scheduledSlot.ThoiGianBatDau))
                return Tv4ServiceResult<SessionDto>.Fail("Không thể xác nhận hoàn thành buổi học khi chưa đến thời gian bắt đầu.", 400);

            if (isTeacher && role != Tv1Roles.Admin)
            {
                if (!session.GioVaoGiaoVien.HasValue)
                    return Tv4ServiceResult<SessionDto>.Fail("Giáo viên cần vào phòng học điểm danh trước khi kết thúc buổi dạy.", 400);

                if (ParseTeacherLeaveTime(session.GhiChuBuoiHoc) != null)
                    return Tv4ServiceResult<SessionDto>.Fail("Bạn đang ở trạng thái tạm rời phòng dạy. Vui lòng vào lại phòng trước khi kết thúc ca học.", 400);

                if (session.DatLich.LichRanhGiaoVien is { } slot)
                {
                    var requiredAt = GetRequiredCompletionUtc(slot.ThoiGianBatDau, slot.ThoiGianKetThuc);
                    if (DateTime.UtcNow < requiredAt)
                    {
                        return Tv4ServiceResult<SessionDto>.Fail(
                            "Chưa đạt tối thiểu 96% thời lượng buổi học để kết thúc ca và nhận học phí. Nếu muốn dừng sớm, vui lòng dùng chức năng Hủy buổi học để hoàn 100% học phí cho học sinh.",
                            400);
                    }
                }
            }

            return await CompleteSessionInternalAsync(session, request, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<Tv4ServiceResult<SessionDto>> CompleteSessionInternalAsync(
        PhienHoc1V1 session,
        CompleteSessionRequest request,
        CancellationToken ct,
        bool markStudentDropped = false)
    {
        if (session.DatLich == null)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy thông tin đặt lịch.", 404);
        if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học đã bị hủy, không thể nghiệm thu.", 400);
        if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.ChoDuyet)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học đang có yêu cầu hủy chờ Admin xét duyệt.", 409);
        if (session.DaHoanThanhNghiemThu)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học này đã được nghiệm thu và quyết toán trước đó.", 409);

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        try
        {
            // Quyết toán dòng tiền TRƯỚC khi đánh dấu Hoàn thành (đảm bảo an toàn kể cả ở chế độ không dùng transaction)
            var settleResult = await walletService.QuyetToanBuoiHocAsync(session.MaDatLich, ct);
            if (!settleResult.Success)
            {
                if (tx != null) await tx.RollbackAsync(CancellationToken.None);
                return Tv4ServiceResult<SessionDto>.Fail($"Lỗi quyết toán học phí: {settleResult.Message}", 400);
            }

            var now = DateTime.UtcNow;
            var currentState = ParseSystemState(session.GhiChuBuoiHoc);
            session.ThoiGianVaoThucTe ??= now;
            session.KetThucThucTe = now;
            session.DaHoanThanhNghiemThu = true;
            session.TrangThai = TrangThaiPhienHoc.DaHoanThanh;
            var rawNote = !string.IsNullOrWhiteSpace(request.GhiChuBuoiHoc)
                ? request.GhiChuBuoiHoc.Trim()
                : session.GhiChuBuoiHoc;
            var cleanNote = StripSystemTags(rawNote);
            session.GhiChuBuoiHoc = WithSystemState(
                cleanNote,
                new SessionSystemState(
                    StudentLeaveUtc: null,
                    TeacherLeaveUtc: null,
                    StudentUnloadUtc: null,
                    TeacherUnloadUtc: null,
                    StudentAliveUtc: null,
                    TeacherAliveUtc: null,
                    StudentAbsent: currentState.StudentAbsent,
                    TeacherAbsent: false,
                    StudentDropped: currentState.StudentDropped || markStudentDropped,
                    StartedOk: false));

            session.DatLich.TrangThai = TrangThaiDatLich.HoanThanh;
            if (session.DatLich.LichRanhGiaoVien != null)
            {
                session.DatLich.LichRanhGiaoVien.TrangThai = TrangThaiLichRanh.HoanThanh;
                if (!db.Database.IsRelational()) session.DatLich.LichRanhGiaoVien.RowVersion = NextRowVersion();
            }

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            var studentUserId = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
            var teacherUserId = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung ?? 0;
            var subjectName = session.DatLich.LichRanhGiaoVien?.MonHoc?.TenMonHoc ?? "môn học";
            var studentJoined = session.GioVaoHocSinh.HasValue;
            var teacherJoined = session.GioVaoGiaoVien.HasValue;
            var studentAbsentOrDropped = !studentJoined || currentState.StudentAbsent || currentState.StudentDropped || markStudentDropped;
            var isViolationClosure = !teacherJoined || studentAbsentOrDropped;

            if (studentUserId > 0)
            {
                if (isViolationClosure)
                {
                    var closeReason = !studentJoined || currentState.StudentAbsent
                        ? $"Buổi học {subjectName} (#{session.MaDatLich}) đã tự động đóng do không ghi nhận học sinh điểm danh vào lớp đúng giờ. Học phí được xử lý theo quy định."
                        : studentAbsentOrDropped
                            ? $"Buổi học {subjectName} (#{session.MaDatLich}) đã tự động đóng do học sinh rời phòng quá thời hạn quy định. Học phí được xử lý theo quy định."
                            : $"Buổi học {subjectName} (#{session.MaDatLich}) đã đóng theo quy định điểm danh của hệ thống.";
                    await SafeNotifyAsync(studentUserId, "Buổi học 1-1 đã đóng", closeReason);
                }
                else
                {
                    await SafeNotifyAsync(studentUserId,
                        "Buổi học 1-1 đã hoàn thành",
                        $"Buổi học {subjectName} (#{session.MaDatLich}) đã hoàn thành. Bạn hãy gửi đánh giá chất lượng cho giáo viên nhé!");
                }
            }
            if (teacherUserId > 0)
            {
                if (isViolationClosure)
                {
                    var teacherMsg = !studentJoined || currentState.StudentAbsent
                        ? $"Ca dạy {subjectName} (#{session.MaDatLich}) đã tự động đóng do học sinh vắng mặt quá thời hạn điểm danh. Học phí đã được chuyển vào ví của bạn theo quy định."
                        : $"Ca dạy {subjectName} (#{session.MaDatLich}) đã tự động đóng do học sinh rời phòng quá thời hạn quy định. Học phí đã được chuyển vào ví của bạn theo quy định.";
                    await SafeNotifyAsync(teacherUserId, "Ca dạy 1-1 đã đóng & xử lý học phí", teacherMsg);
                }
                else
                {
                    await SafeNotifyAsync(teacherUserId,
                        "Nhận học phí buổi dạy 1-1",
                        $"Buổi dạy {subjectName} (#{session.MaDatLich}) đã hoàn thành. Học phí đã được chuyển vào ví của bạn.");
                }
            }

            var activeRate = await GetActiveCommissionRateAsync(ct);
            return Tv4ServiceResult<SessionDto>.Ok(MapSession(session, activeRate), "Đã xác nhận hoàn thành buổi học và cộng học phí vào ví thành công.");
        }
        catch (Exception ex)
        {
            if (tx != null) await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            logger.LogError(ex, "Lỗi nghiệm thu phiên học #{SessionId}", session.MaPhienHoc);
            return Tv4ServiceResult<SessionDto>.Fail("Không thể hoàn tất nghiệm thu buổi học lúc này.", 500);
        }
    }

    public async Task<int> AutoCompleteOverdueSessionsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var count = 0;
        var handledSessionIds = new HashSet<int>();

        // Pass -1: Phát hiện mất Wi-Fi / rớt mạng đột ngột (quá HeartbeatTimeoutSeconds không có _ALIVE mới) -> chuyển sang _UNLOAD như Đóng tab
        var staleAliveCandidates = await db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        (p.DatLich.YeuCauHuyBuoi == null || p.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi) &&
                        p.GhiChuBuoiHoc != null &&
                        p.GhiChuBuoiHoc.Contains("_ALIVE="))
            .Select(p => new { p.MaPhienHoc, p.MaDatLich })
            .ToListAsync(ct);

        foreach (var item in staleAliveCandidates)
        {
            var gate = TutoringConcurrencyLocks.GetBookingLock(item.MaDatLich);
            await gate.WaitAsync(ct);
            try
            {
                var session = await LoadSessionForProcessingAsync(item.MaPhienHoc, ct);
                if (session?.DatLich == null || session.DaHoanThanhNghiemThu) continue;
                if (session.DatLich.TrangThai != TrangThaiDatLich.DaDat && session.DatLich.TrangThai != TrangThaiDatLich.DangDienRa) continue;
                if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi) continue;

                if (await PromoteStaleHeartbeatsForSessionAsync(session, DateTime.UtcNow, ct))
                    count++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi kiểm tra heartbeat mất kết nối cho phiên học #{SessionId}", item.MaPhienHoc);
                db.ChangeTracker.Clear();
            }
            finally
            {
                gate.Release();
            }
        }

        // Pass 0: Đóng web quá 1 phút -> đánh dấu vắng mặt (_ABSENT=1) và kích hoạt bộ đếm Tạm rời phòng 10 phút (không phạt nếu đóng tab sau ThoiGianKetThuc / >= 96%; hủy điểm danh nếu rời phòng chờ < startUtc)
        var pendingUnloadSessions = await db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        (p.DatLich.YeuCauHuyBuoi == null || p.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi) &&
                        p.GhiChuBuoiHoc != null &&
                        p.GhiChuBuoiHoc.Contains("_UNLOAD="))
            .Select(p => new { p.MaPhienHoc, p.MaDatLich })
            .ToListAsync(ct);

        foreach (var item in pendingUnloadSessions)
        {
            var gate = TutoringConcurrencyLocks.GetBookingLock(item.MaDatLich);
            await gate.WaitAsync(ct);
            try
            {
                var session = await LoadSessionForProcessingAsync(item.MaPhienHoc, ct);
                if (session?.DatLich == null || session.DaHoanThanhNghiemThu) continue;
                if (session.DatLich.TrangThai != TrangThaiDatLich.DaDat && session.DatLich.TrangThai != TrangThaiDatLich.DangDienRa) continue;
                if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi) continue;

                if (await TryPromoteExpiredUnloadAsync(session, DateTime.UtcNow, ct))
                    count++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi xử lý Pass 0 cho phiên học #{SessionId}", item.MaPhienHoc);
                db.ChangeTracker.Clear();
            }
            finally
            {
                gate.Release();
            }
        }

        // Pass 1 (Mốc +15 phút đầu giờ): Kiểm tra 3 kịch bản vắng mặt đầu giờ
        var initialCheckDeadline = now.AddMinutes(-15);
        var initialCandidates = await db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        (p.DatLich.YeuCauHuyBuoi == null || p.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi) &&
                        p.DatLich.LichRanhGiaoVien != null &&
                        p.DatLich.LichRanhGiaoVien.ThoiGianBatDau <= initialCheckDeadline &&
                        (p.GhiChuBuoiHoc == null || !p.GhiChuBuoiHoc.Contains("[SYS:STARTED_OK=1]")))
            .Select(p => new { p.MaPhienHoc, p.MaDatLich })
            .ToListAsync(ct);

        foreach (var item in initialCandidates)
        {
            var gate = TutoringConcurrencyLocks.GetBookingLock(item.MaDatLich);
            await gate.WaitAsync(ct);
            try
            {
                var session = await LoadSessionForProcessingAsync(item.MaPhienHoc, ct);
                if (session == null) continue;

                var res = await EvaluateInitial15MinNoShowForSessionAsync(session, DateTime.UtcNow, ct);
                if (res.Handled)
                {
                    count++;
                    handledSessionIds.Add(item.MaPhienHoc);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi xử lý Pass 1 cho phiên học #{SessionId}", item.MaPhienHoc);
                db.ChangeTracker.Clear();
            }
            finally
            {
                gate.Release();
            }
        }

        // Pass 1AB: Xử lý rời phòng 10 phút (đơn phương hoặc cả hai đều rời phòng tính theo bộ đếm của người rời trước)
        var leaveCandidateSessions = await db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        (p.DatLich.YeuCauHuyBuoi == null || p.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi) &&
                        p.GioVaoGiaoVien != null &&
                        p.DatLich.LichRanhGiaoVien != null &&
                        p.GhiChuBuoiHoc != null &&
                        (p.GhiChuBuoiHoc.Contains("[SYS:GV_ROI=") ||
                         p.GhiChuBuoiHoc.Contains("[SYS:HS_ROI=") ||
                         p.GhiChuBuoiHoc.Contains("[SYS:GV_ABSENT=1]") ||
                         p.GhiChuBuoiHoc.Contains("[SYS:HS_ABSENT=1]")))
            .Select(p => new
            {
                p.MaPhienHoc,
                p.MaDatLich
            })
            .ToListAsync(ct);

        foreach (var item in leaveCandidateSessions)
        {
            if (handledSessionIds.Contains(item.MaPhienHoc)) continue;

            var gate = TutoringConcurrencyLocks.GetBookingLock(item.MaDatLich);
            await gate.WaitAsync(ct);
            try
            {
                var session = await LoadSessionForProcessingAsync(item.MaPhienHoc, ct);
                if (session?.DatLich == null || session.DaHoanThanhNghiemThu) continue;
                if (session.DatLich.TrangThai != TrangThaiDatLich.DaDat && session.DatLich.TrangThai != TrangThaiDatLich.DangDienRa) continue;
                if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi) continue;
                if (session.DatLich.LichRanhGiaoVien == null || !session.GioVaoGiaoVien.HasValue) continue;

                var freshNow = DateTime.UtcNow;
                var freshState = ParseSystemState(session.GhiChuBuoiHoc);
                var freshSlot = session.DatLich.LichRanhGiaoVien;
                var freshStartUtc = AsUtc(freshSlot.ThoiGianBatDau);
                var freshEndUtc = AsUtc(freshSlot.ThoiGianKetThuc);
                var freshRequiredAt = GetRequiredCompletionUtc(freshStartUtc, freshEndUtc);

                // Dọn tag rời phòng nếu mốc rời hợp lệ >= 96% thời lượng
                var clearedPostThresholdTag = false;
                if (freshState.StudentLeaveUtc.HasValue && AsUtc(freshState.StudentLeaveUtc.Value) >= freshRequiredAt)
                {
                    freshState = freshState with { StudentLeaveUtc = null, StudentUnloadUtc = null, StudentAbsent = false };
                    clearedPostThresholdTag = true;
                }
                if (freshState.TeacherLeaveUtc.HasValue && AsUtc(freshState.TeacherLeaveUtc.Value) >= freshRequiredAt)
                {
                    freshState = freshState with { TeacherLeaveUtc = null, TeacherUnloadUtc = null, TeacherAbsent = false };
                    clearedPostThresholdTag = true;
                }
                if (clearedPostThresholdTag)
                {
                    session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, freshState);
                    await db.SaveChangesAsync(ct);
                    count++;
                }

                var decision = EvaluateLeaveSettlementCandidate(session, freshState, freshNow, forBackgroundJob: true);
                if (decision.Kind == LeaveSettlementKind.BothLeft)
                {
                    if (await AutoCloseBothLeftViolationInternalAsync(session.MaPhienHoc, ct))
                    {
                        count++;
                        handledSessionIds.Add(item.MaPhienHoc);
                    }
                }
                else if (decision.Kind == LeaveSettlementKind.TeacherOnlyLeft && decision.TriggerUtc.HasValue)
                {
                    if (await AutoRefundTeacherLeaveViolationInternalAsync(
                            session.MaPhienHoc,
                            decision.TriggerUtc.Value,
                            ct,
                            bypassLeaveDurationCheck: decision.BypassDurationCheck))
                    {
                        count++;
                        handledSessionIds.Add(item.MaPhienHoc);
                    }
                }
                else if (decision.Kind == LeaveSettlementKind.StudentOnlyLeft)
                {
                    var res = await CompleteSessionInternalAsync(
                        session,
                        new CompleteSessionRequest($"Tự động kết thúc do học sinh rời phòng quá {MaxTemporaryLeaveMinutes} phút."),
                        ct,
                        markStudentDropped: true);
                    if (res.Success)
                    {
                        count++;
                        handledSessionIds.Add(item.MaPhienHoc);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi xử lý Pass 1AB cho phiên học #{SessionId}", item.MaPhienHoc);
                db.ChangeTracker.Clear();
            }
            finally
            {
                gate.Release();
            }
        }

        // Pass 2: Phiên học quá hạn >= ThoiGianKetThuc + 2 giờ
        var threshold = now.AddHours(-2);
        var overdueSessions = await db.PhienHoc1V1s
            .AsNoTracking()
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        (p.DatLich.YeuCauHuyBuoi == null || p.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi) &&
                        p.DatLich.LichRanhGiaoVien != null &&
                        p.DatLich.LichRanhGiaoVien.ThoiGianKetThuc <= threshold)
            .Select(p => new { p.MaPhienHoc, p.MaDatLich })
            .ToListAsync(ct);

        foreach (var item in overdueSessions)
        {
            if (handledSessionIds.Contains(item.MaPhienHoc)) continue;

            var gate = TutoringConcurrencyLocks.GetBookingLock(item.MaDatLich);
            await gate.WaitAsync(ct);
            try
            {
                var session = await LoadSessionForProcessingAsync(item.MaPhienHoc, ct);
                if (session?.DatLich == null || session.DaHoanThanhNghiemThu) continue;
                if (session.DatLich.TrangThai != TrangThaiDatLich.DaDat && session.DatLich.TrangThai != TrangThaiDatLich.DangDienRa) continue;
                if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi) continue;

                var slot = session.DatLich.LichRanhGiaoVien;
                if (slot == null || AsUtc(slot.ThoiGianKetThuc) > DateTime.UtcNow.AddHours(-2)) continue;

                var state = ParseSystemState(session.GhiChuBuoiHoc);
                var startUtc = AsUtc(slot.ThoiGianBatDau);
                var requiredAt = GetRequiredCompletionUtc(startUtc, AsUtc(slot.ThoiGianKetThuc));

                var gvLeftEarly = (state.TeacherLeaveUtc.HasValue && AsUtc(state.TeacherLeaveUtc.Value) < requiredAt) || state.TeacherAbsent;
                var hsLeftEarly = (state.StudentLeaveUtc.HasValue && AsUtc(state.StudentLeaveUtc.Value) < requiredAt) || state.StudentAbsent;

                if (session.GioVaoGiaoVien.HasValue && session.GioVaoHocSinh.HasValue && gvLeftEarly && hsLeftEarly)
                {
                    if (await AutoCloseBothLeftViolationInternalAsync(session.MaPhienHoc, ct))
                        count++;
                    continue;
                }

                if (session.GioVaoGiaoVien.HasValue && gvLeftEarly && !hsLeftEarly)
                {
                    var triggerAt = AsUtc(state.TeacherLeaveUtc) ?? startUtc;
                    if (await AutoRefundTeacherLeaveViolationInternalAsync(session.MaPhienHoc, triggerAt, ct, bypassLeaveDurationCheck: true))
                        count++;
                    continue;
                }

                if (session.GioVaoGiaoVien.HasValue)
                {
                    var res = await CompleteSessionInternalAsync(
                        session,
                        new CompleteSessionRequest(hsLeftEarly
                            ? "Tự động kết thúc do học sinh rời phòng và không quay lại trước khi kết thúc ca học."
                            : "Tự động kết thúc sau 2 giờ kết thúc ca học."),
                        ct,
                        markStudentDropped: hsLeftEarly && session.GioVaoHocSinh.HasValue);
                    if (res.Success) count++;
                }
                else
                {
                    var studentPresent = session.GioVaoHocSinh.HasValue && !state.StudentAbsent && !state.StudentLeaveUtc.HasValue;
                    if (await AutoRefundNoShowSessionInternalAsync(session.MaPhienHoc, bothAbsent: !studentPresent, ct))
                        count++;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi xử lý Pass 2 cho phiên học #{SessionId}", item.MaPhienHoc);
                db.ChangeTracker.Clear();
            }
            finally
            {
                gate.Release();
            }
        }

        return count;
    }

    private async Task<bool> PromoteStaleHeartbeatsForSessionAsync(PhienHoc1V1 session, DateTime now, CancellationToken ct)
    {
        if (session.DatLich == null || session.DaHoanThanhNghiemThu) return false;

        var state = ParseSystemState(session.GhiChuBuoiHoc);
        var slot = session.DatLich.LichRanhGiaoVien;
        var startUtc = slot != null ? AsUtc(slot.ThoiGianBatDau) : (DateTime?)null;
        var endUtc = slot != null ? AsUtc(slot.ThoiGianKetThuc) : (DateTime?)null;
        var requiredAt = (startUtc.HasValue && endUtc.HasValue)
            ? GetRequiredCompletionUtc(startUtc.Value, endUtc.Value)
            : (DateTime?)null;

        var hsAlive = AsUtc(state.StudentAliveUtc);
        var gvAlive = AsUtc(state.TeacherAliveUtc);

        bool hsStale = session.GioVaoHocSinh.HasValue
            && !state.StudentLeaveUtc.HasValue
            && !state.StudentUnloadUtc.HasValue
            && !state.StudentAbsent
            && hsAlive.HasValue
            && (now - hsAlive.Value).TotalSeconds >= HeartbeatTimeoutSeconds;

        bool gvStale = session.GioVaoGiaoVien.HasValue
            && !state.TeacherLeaveUtc.HasValue
            && !state.TeacherUnloadUtc.HasValue
            && !state.TeacherAbsent
            && gvAlive.HasValue
            && (now - gvAlive.Value).TotalSeconds >= HeartbeatTimeoutSeconds;

        if (!hsStale && !gvStale)
            return false;

        bool IsExemptByTime(DateTime aliveUtc)
        {
            var disconnectApprox = aliveUtc.AddSeconds(HeartbeatTimeoutSeconds);
            return (endUtc.HasValue && disconnectApprox >= endUtc.Value)
                || (requiredAt.HasValue && disconnectApprox >= requiredAt.Value);
        }

        DateTime ComputeUnloadStamp(DateTime aliveUtc)
        {
            var disconnectApprox = aliveUtc.AddSeconds(HeartbeatTimeoutSeconds);
            var stamp = now.AddSeconds(-UnloadGraceSeconds);
            if (startUtc.HasValue && disconnectApprox < startUtc.Value && stamp >= startUtc.Value)
                stamp = startUtc.Value.AddSeconds(-1);
            return stamp;
        }

        var updated = state;
        bool hsPromotedToUnload = false;
        bool gvPromotedToUnload = false;

        if (hsStale)
        {
            if (IsExemptByTime(hsAlive!.Value))
            {
                updated = updated with { StudentAliveUtc = null };
            }
            else
            {
                updated = updated with
                {
                    StudentAliveUtc = null,
                    StudentUnloadUtc = ComputeUnloadStamp(hsAlive.Value)
                };
                hsPromotedToUnload = true;
            }
        }

        if (gvStale)
        {
            if (IsExemptByTime(gvAlive!.Value))
            {
                updated = updated with { TeacherAliveUtc = null };
            }
            else
            {
                updated = updated with
                {
                    TeacherAliveUtc = null,
                    TeacherUnloadUtc = ComputeUnloadStamp(gvAlive.Value)
                };
                gvPromotedToUnload = true;
            }
        }

        if (Equals(updated, state))
            return false;

        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, updated);
        await db.SaveChangesAsync(ct);

        var studentUserId = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
        var teacherUserId = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung ?? 0;

        if (hsPromotedToUnload && teacherUserId > 0)
        {
            await SafeNotifyAsync(teacherUserId,
                "Học sinh tạm mất kết nối mạng",
                $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} bị gián đoạn kết nối mạng tại phòng #{session.MaPhong}; hệ thống đang chờ tối đa {UnloadConfirmationMinutes} phút xác nhận trước khi tính tạm rời phòng.");
        }

        if (gvPromotedToUnload && studentUserId > 0)
        {
            await SafeNotifyAsync(studentUserId,
                "Giáo viên tạm mất kết nối mạng",
                $"Giáo viên {session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.NguoiDung?.HoTen} bị gián đoạn kết nối mạng tại phòng #{session.MaPhong}; hệ thống đang chờ tối đa {UnloadConfirmationMinutes} phút xác nhận trước khi tính tạm rời phòng.");
        }

        return true;
    }

    private async Task<bool> TryPromoteExpiredUnloadAsync(PhienHoc1V1 session, DateTime now, CancellationToken ct)
    {
        if (session.DatLich == null || session.DaHoanThanhNghiemThu) return false;

        var state = ParseSystemState(session.GhiChuBuoiHoc);
        var slot = session.DatLich.LichRanhGiaoVien;
        var startUtc = slot != null ? AsUtc(slot.ThoiGianBatDau) : (DateTime?)null;
        var endUtc = slot != null ? AsUtc(slot.ThoiGianKetThuc) : (DateTime?)null;
        var requiredAt = (startUtc.HasValue && endUtc.HasValue)
            ? GetRequiredCompletionUtc(startUtc.Value, endUtc.Value)
            : (DateTime?)null;

        var hsUnload = AsUtc(state.StudentUnloadUtc);
        var gvUnload = AsUtc(state.TeacherUnloadUtc);

        bool clearStudentUnloadAfterEndOrRequired = hsUnload.HasValue &&
            ((endUtc.HasValue && hsUnload.Value >= endUtc.Value) || (requiredAt.HasValue && hsUnload.Value >= requiredAt.Value));
        bool resetStudentWaiting = !clearStudentUnloadAfterEndOrRequired && hsUnload.HasValue && startUtc.HasValue && hsUnload.Value < startUtc.Value &&
            ((now >= startUtc.Value && (now - hsUnload.Value).TotalSeconds >= UnloadGraceSeconds) || (now - hsUnload.Value).TotalSeconds >= UnloadConfirmationSeconds);
        bool promoteStudent = !clearStudentUnloadAfterEndOrRequired && !resetStudentWaiting && hsUnload.HasValue &&
            (!startUtc.HasValue || hsUnload.Value >= startUtc.Value) && (now - hsUnload.Value).TotalSeconds >= UnloadConfirmationSeconds;

        bool clearTeacherUnloadAfterEndOrRequired = gvUnload.HasValue &&
            ((endUtc.HasValue && gvUnload.Value >= endUtc.Value) || (requiredAt.HasValue && gvUnload.Value >= requiredAt.Value));
        bool resetTeacherWaiting = !clearTeacherUnloadAfterEndOrRequired && gvUnload.HasValue && startUtc.HasValue && gvUnload.Value < startUtc.Value &&
            ((now >= startUtc.Value && (now - gvUnload.Value).TotalSeconds >= UnloadGraceSeconds) || (now - gvUnload.Value).TotalSeconds >= UnloadConfirmationSeconds);
        bool promoteTeacher = !clearTeacherUnloadAfterEndOrRequired && !resetTeacherWaiting && gvUnload.HasValue &&
            (!startUtc.HasValue || gvUnload.Value >= startUtc.Value) && (now - gvUnload.Value).TotalSeconds >= UnloadConfirmationSeconds;

        if (!clearStudentUnloadAfterEndOrRequired && !resetStudentWaiting && !promoteStudent &&
            !clearTeacherUnloadAfterEndOrRequired && !resetTeacherWaiting && !promoteTeacher)
        {
            return false;
        }

        DateTime ComputePromotedLeaveUtc(DateTime unloadUtc)
        {
            var promoted = unloadUtc.AddMinutes(UnloadConfirmationMinutes);
            if (requiredAt.HasValue && unloadUtc < requiredAt.Value && promoted >= requiredAt.Value)
                promoted = requiredAt.Value.AddSeconds(-1);
            return promoted;
        }

        var updated = state;
        if (clearStudentUnloadAfterEndOrRequired)
        {
            updated = updated with { StudentUnloadUtc = null, StudentAliveUtc = null };
        }
        else if (resetStudentWaiting)
        {
            session.GioVaoHocSinh = null;
            updated = updated with
            {
                StudentUnloadUtc = null,
                StudentAliveUtc = null,
                StudentLeaveUtc = null,
                StudentAbsent = false,
                StudentLeaveAccumulatedSeconds = 0
            };
        }
        else if (promoteStudent)
        {
            var promotedHsLeave = ComputePromotedLeaveUtc(hsUnload!.Value);
            updated = updated with
            {
                StudentUnloadUtc = null,
                StudentAliveUtc = null,
                StudentAbsent = true,
                StudentLeaveUtc = updated.StudentLeaveUtc ?? promotedHsLeave
            };
        }

        if (clearTeacherUnloadAfterEndOrRequired)
        {
            updated = updated with { TeacherUnloadUtc = null, TeacherAliveUtc = null };
        }
        else if (resetTeacherWaiting)
        {
            session.GioVaoGiaoVien = null;
            updated = updated with
            {
                TeacherUnloadUtc = null,
                TeacherAliveUtc = null,
                TeacherLeaveUtc = null,
                TeacherAbsent = false,
                TeacherLeaveAccumulatedSeconds = 0
            };
        }
        else if (promoteTeacher)
        {
            var promotedGvLeave = ComputePromotedLeaveUtc(gvUnload!.Value);
            updated = updated with
            {
                TeacherUnloadUtc = null,
                TeacherAliveUtc = null,
                TeacherAbsent = true,
                TeacherLeaveUtc = updated.TeacherLeaveUtc ?? promotedGvLeave
            };
        }

        session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, updated);

        if ((resetStudentWaiting || resetTeacherWaiting) &&
            startUtc.HasValue &&
            session.GioVaoHocSinh == null && session.GioVaoGiaoVien == null &&
            session.DatLich.TrangThai == TrangThaiDatLich.DangDienRa)
        {
            session.TrangThai = TrangThaiPhienHoc.ChuaDienRa;
            session.ThoiGianVaoThucTe = null;
            session.DatLich.TrangThai = TrangThaiDatLich.DaDat;
            if (slot != null)
            {
                slot.TrangThai = TrangThaiLichRanh.DaDat;
                if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
            }
        }

        await db.SaveChangesAsync(ct);

        var studentUserId = session.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
        var teacherUserId = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung ?? 0;

        if (resetStudentWaiting && teacherUserId > 0)
        {
            await SafeNotifyAsync(teacherUserId,
                "Học sinh đã rời phòng chờ trước giờ bắt đầu",
                $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} đã rời khỏi phòng chờ trước giờ bắt đầu và chưa quay lại điểm danh.");
        }

        if (resetTeacherWaiting && studentUserId > 0)
        {
            await SafeNotifyAsync(studentUserId,
                "Giáo viên đã rời phòng chờ trước giờ bắt đầu",
                $"Giáo viên {session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.NguoiDung?.HoTen} đã rời khỏi phòng chờ trước giờ bắt đầu và chưa quay lại điểm danh.");
        }

        if (promoteStudent && teacherUserId > 0)
        {
            var hsCountdownStart = updated.StudentLeaveUtc.HasValue ? AsUtc(updated.StudentLeaveUtc.Value) : hsUnload;
            var hsRemainMinutes = hsCountdownStart.HasValue
                ? Math.Max(0, (int)Math.Ceiling((hsCountdownStart.Value.AddMinutes(MaxTemporaryLeaveMinutes) - now).TotalMinutes) - (int)Math.Floor(updated.StudentLeaveAccumulatedSeconds / 60.0))
                : 0;
            var hsCountdownText = hsRemainMinutes > 0
                ? $"hệ thống đã kích hoạt bộ đếm tạm rời phòng ({hsRemainMinutes} phút còn lại trước khi tự động đóng ca)."
                : "hệ thống đang tiến hành kiểm tra để tự động kết thúc buổi học theo quy định.";
            await SafeNotifyAsync(teacherUserId,
                $"Học sinh rời phòng và vắng mặt (quá {UnloadConfirmationMinutes} phút đóng web)",
                $"Học sinh {session.DatLich.HoSoHocSinh?.NguoiDung?.HoTen} đã đóng trang học quá {UnloadConfirmationMinutes} phút mà chưa quay lại phòng #{session.MaPhong}; {hsCountdownText}");
        }

        if (promoteTeacher && studentUserId > 0)
        {
            var gvCountdownStart = updated.TeacherLeaveUtc.HasValue ? AsUtc(updated.TeacherLeaveUtc.Value) : gvUnload;
            var gvRemainMinutes = gvCountdownStart.HasValue
                ? Math.Max(0, (int)Math.Ceiling((gvCountdownStart.Value.AddMinutes(MaxTemporaryLeaveMinutes) - now).TotalMinutes) - (int)Math.Floor(updated.TeacherLeaveAccumulatedSeconds / 60.0))
                : 0;
            var gvCountdownText = gvRemainMinutes > 0
                ? $"hệ thống đã kích hoạt bộ đếm tạm rời phòng ({gvRemainMinutes} phút còn lại để bảo vệ học sinh)."
                : "hệ thống đang tiến hành kiểm tra áp dụng quy định bảo vệ học sinh.";
            await SafeNotifyAsync(studentUserId,
                $"Giáo viên rời phòng và vắng mặt (quá {UnloadConfirmationMinutes} phút đóng web)",
                $"Giáo viên {session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.NguoiDung?.HoTen} đã đóng trang dạy quá {UnloadConfirmationMinutes} phút mà chưa quay lại phòng #{session.MaPhong}; {gvCountdownText}");
        }

        return clearStudentUnloadAfterEndOrRequired || clearTeacherUnloadAfterEndOrRequired || resetStudentWaiting || resetTeacherWaiting || promoteStudent || promoteTeacher;
    }

    private async Task<(bool Handled, string? Message)> EvaluateInitial15MinNoShowForSessionAsync(
        PhienHoc1V1 session,
        DateTime now,
        CancellationToken ct)
    {
        if (session.DatLich == null || session.DaHoanThanhNghiemThu) return (false, null);
        if (session.DatLich.TrangThai != TrangThaiDatLich.DaDat && session.DatLich.TrangThai != TrangThaiDatLich.DangDienRa)
            return (false, null);
        if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi)
            return (false, null);

        var slot = session.DatLich.LichRanhGiaoVien;
        if (slot == null) return (false, null);
        var startUtc = AsUtc(slot.ThoiGianBatDau);
        if (now < startUtc.AddMinutes(15))
            return (false, null);

        var state = ParseSystemState(session.GhiChuBuoiHoc);
        if (state.StartedOk) return (false, null);

        var waitingUnloadReset = false;
        if (state.StudentUnloadUtc.HasValue && AsUtc(state.StudentUnloadUtc.Value) < startUtc)
        {
            session.GioVaoHocSinh = null;
            state = state with { StudentUnloadUtc = null, StudentAliveUtc = null };
            waitingUnloadReset = true;
        }
        if (state.TeacherUnloadUtc.HasValue && AsUtc(state.TeacherUnloadUtc.Value) < startUtc)
        {
            session.GioVaoGiaoVien = null;
            state = state with { TeacherUnloadUtc = null, TeacherAliveUtc = null };
            waitingUnloadReset = true;
        }
        if (waitingUnloadReset)
        {
            session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state);
            await db.SaveChangesAsync(ct);
        }

        bool studentPresent = session.GioVaoHocSinh.HasValue && !state.StudentAbsent;
        bool teacherPresent = session.GioVaoGiaoVien.HasValue && !state.TeacherAbsent;

        if (studentPresent && teacherPresent)
        {
            session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, state with { StartedOk = true });
            await db.SaveChangesAsync(ct);
            return (false, null);
        }

        if (studentPresent && !teacherPresent)
        {
            var refunded = await AutoRefundNoShowSessionInternalAsync(session.MaPhienHoc, bothAbsent: false, ct);
            return refunded
                ? (true, "Buổi học đã bị hủy do giáo viên không vào phòng dạy đúng giờ (quá 15 phút đầu giờ). Hệ thống đã hoàn 100% học phí cho học sinh.")
                : (false, null);
        }

        if (teacherPresent && !studentPresent)
        {
            var completed = await CompleteSessionInternalAsync(
                session,
                new CompleteSessionRequest("Học sinh vắng mặt sau 15 phút đầu giờ, hệ thống tự động kết thúc buổi dạy và chuyển học phí cho giáo viên theo quy định."),
                ct);
            return completed.Success
                ? (true, "Học sinh đã vắng mặt quá 15 phút đầu giờ. Hệ thống đã tự động kết thúc buổi dạy và chuyển học phí cho giáo viên.")
                : (false, null);
        }

        var bothRefunded = await AutoRefundNoShowSessionInternalAsync(session.MaPhienHoc, bothAbsent: true, ct);
        return bothRefunded
            ? (true, "Cả giáo viên và học sinh đều không vào phòng học đúng giờ. Hệ thống đã hủy ca học và hoàn 100% học phí về ví học sinh.")
            : (false, null);
    }

    // Caller must hold TutoringConcurrencyLocks.GetBookingLock(maDatLich)
    private async Task<bool> AutoRefundNoShowSessionInternalAsync(int sessionId, bool bothAbsent, CancellationToken ct)
    {
        var session = await db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == sessionId, ct);

        if (session?.DatLich == null || session.DaHoanThanhNghiemThu)
            return false;

        var state = ParseSystemState(session.GhiChuBuoiHoc);
        bool teacherPresent = session.GioVaoGiaoVien.HasValue && !state.TeacherAbsent;
        if (teacherPresent) return false;

        var booking = session.DatLich;
        if (booking.TrangThai != TrangThaiDatLich.DaDat && booking.TrangThai != TrangThaiDatLich.DangDienRa)
            return false;
        if (booking.YeuCauHuyBuoi != null && booking.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi)
            return false;

        var slot = booking.LichRanhGiaoVien;
        var studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
        var teacherUserId = slot?.HoSoGiaoVien?.MaNguoiDung ?? 0;
        var actorUserId = bothAbsent
            ? (studentUserId > 0 ? studentUserId : teacherUserId)
            : (teacherUserId > 0 ? teacherUserId : studentUserId);
        if (actorUserId <= 0) return false;

        var bothEnteredThenLeft = bothAbsent && session.GioVaoGiaoVien.HasValue && session.GioVaoHocSinh.HasValue;
        var lyDo = bothEnteredThenLeft
            ? "Cả giáo viên và học sinh đều rời phòng và vắng mặt quá thời hạn điểm danh đầu giờ, hệ thống tự động đóng ca và hoàn 100% học phí cho học sinh."
            : bothAbsent
                ? "Cả giáo viên và học sinh đều không vào phòng học đúng giờ."
                : "Giáo viên vắng mặt quá 15 phút đầu giờ, hệ thống tự động hủy ca và hoàn 100% học phí cho học sinh.";

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var existingCancel = booking.YeuCauHuyBuoi;
        var prevCancelUser = existingCancel?.MaNguoiDungHuy ?? 0;
        var prevCancelTime = existingCancel?.ThoiGianHuy ?? DateTime.UtcNow;
        var prevCancelReason = existingCancel?.LyDoHuy;
        var prevRefundAmount = existingCancel?.SoTienDuocHoan ?? 0;
        var prevDungHan = existingCancel?.DungHan ?? false;
        var prevTrangThai = existingCancel?.TrangThai ?? TrangThaiYeuCauHuy.TuChoi;
        var prevNguoiDuyet = existingCancel?.NguoiDuyet;
        var prevDaDuyet = existingCancel?.DaDuyet ?? false;

        try
        {
            var now = DateTime.UtcNow;
            YeuCauHuyBuoi yc;
            if (existingCancel != null)
            {
                yc = existingCancel;
                yc.MaNguoiDungHuy = actorUserId;
                yc.ThoiGianHuy = now;
                yc.LyDoHuy = lyDo;
                yc.SoTienDuocHoan = booking.GiaTien;
                yc.DungHan = true;
                yc.TrangThai = TrangThaiYeuCauHuy.DaDuyet;
                yc.DaDuyet = true;
                yc.NguoiDuyet = null;
            }
            else
            {
                yc = new YeuCauHuyBuoi
                {
                    MaDatLich = booking.MaDatLich,
                    MaNguoiDungHuy = actorUserId,
                    ThoiGianHuy = now,
                    LyDoHuy = lyDo,
                    SoTienDuocHoan = booking.GiaTien,
                    DungHan = true,
                    TrangThai = TrangThaiYeuCauHuy.DaDuyet,
                    DaDuyet = true,
                    NguoiDuyet = null
                };
                db.YeuCauHuyBuois.Add(yc);
            }

            await db.SaveChangesAsync(ct);

            var noShowDesc = bothEnteredThenLeft
                ? $"Hoàn 100% ({booking.GiaTien:N0}đ) do cả hai bên rời phòng quá thời hạn điểm danh đầu giờ [DatLich:#{booking.MaDatLich}] [YeuCauHuy:#{yc.MaYeuCauHuy}]"
                : bothAbsent
                    ? $"Hoàn 100% ({booking.GiaTien:N0}đ) do cả hai bên vắng mặt [DatLich:#{booking.MaDatLich}] [YeuCauHuy:#{yc.MaYeuCauHuy}]"
                    : $"Hoàn 100% ({booking.GiaTien:N0}đ) do giáo viên vắng mặt đầu giờ [DatLich:#{booking.MaDatLich}] [YeuCauHuy:#{yc.MaYeuCauHuy}]";
            var refundResult = await walletService.HoanTienHuyLichAsync(yc.MaYeuCauHuy, booking.MaDatLich, booking.GiaTien, ct, lyDoMoTa: noShowDesc);
            if (!refundResult.Success)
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

                logger.LogWarning("Không thể tự động hoàn tiền buổi vắng mặt #{SessionId}: {Reason}", sessionId, refundResult.Message);
                return false;
            }

            booking.TrangThai = TrangThaiDatLich.DaHuy;
            booking.NguoiHuy = actorUserId;
            if (slot != null)
            {
                slot.TrangThai = TrangThaiLichRanh.DaHuy;
                if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
            }

            session.TrangThai = TrangThaiPhienHoc.VangMat;
            var cleanNote = StripSystemTags(session.GhiChuBuoiHoc);
            session.GhiChuBuoiHoc = string.IsNullOrWhiteSpace(cleanNote) ? lyDo : cleanNote;

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            var subjectName = slot?.MonHoc?.TenMonHoc ?? "môn học";
            if (bothAbsent)
            {
                if (studentUserId > 0)
                {
                    await SafeNotifyAsync(studentUserId,
                        bothEnteredThenLeft ? "Buổi học đã đóng do cả hai rời phòng" : "Buổi học bị hủy do cả hai bên vắng mặt",
                        bothEnteredThenLeft
                            ? $"Cả giáo viên và học sinh đều rời phòng và vắng mặt quá thời hạn điểm danh đầu giờ cho buổi {subjectName} (#{booking.MaDatLich}). Hệ thống đã đóng ca và hoàn {booking.GiaTien:N0}đ vào ví của bạn."
                            : $"Cả giáo viên và học sinh đều không vào phòng học đúng giờ cho buổi {subjectName} (#{booking.MaDatLich}). Hệ thống đã hủy ca học và hoàn {booking.GiaTien:N0}đ vào ví của bạn.");
                }
                if (teacherUserId > 0)
                {
                    await SafeNotifyAsync(teacherUserId,
                        bothEnteredThenLeft ? "Ca dạy đã đóng do cả hai rời phòng" : "Ca dạy bị hủy do cả hai bên vắng mặt",
                        bothEnteredThenLeft
                            ? $"Cả giáo viên và học sinh đều rời phòng và vắng mặt quá thời hạn điểm danh đầu giờ cho buổi {subjectName} (#{booking.MaDatLich}). Hệ thống đã đóng ca và hoàn học phí về ví học sinh."
                            : $"Cả giáo viên và học sinh đều không vào phòng học đúng giờ cho buổi {subjectName} (#{booking.MaDatLich}). Hệ thống đã đóng ca và hoàn học phí về ví học sinh.");
                }
            }
            else
            {
                if (studentUserId > 0)
                {
                    await SafeNotifyAsync(studentUserId,
                        "Hoàn 100% học phí do giáo viên vắng mặt",
                        $"Buổi học {subjectName} (#{booking.MaDatLich}) đã quá 15 phút đầu giờ nhưng giáo viên chưa vào lớp. Hệ thống đã tự động hủy buổi học và hoàn {booking.GiaTien:N0}đ vào ví của bạn.");
                }
                if (teacherUserId > 0)
                {
                    await SafeNotifyAsync(teacherUserId,
                        "Buổi dạy bị hủy do vắng mặt đầu giờ",
                        $"Buổi dạy {subjectName} (#{booking.MaDatLich}) đã quá 15 phút đầu giờ nhưng không ghi nhận giáo viên có mặt. Hệ thống đã tự động hủy buổi học và hoàn 100% học phí cho học sinh.");
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            if (tx != null) await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            logger.LogError(ex, "Lỗi tự động hoàn tiền buổi vắng mặt #{SessionId}", sessionId);
            return false;
        }
    }

    // Caller must hold TutoringConcurrencyLocks.GetBookingLock(maDatLich)
    private async Task<bool> AutoRefundTeacherLeaveViolationInternalAsync(int sessionId, DateTime gvLeftAtUtc, CancellationToken ct, bool bypassLeaveDurationCheck = false)
    {
        var session = await db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == sessionId, ct);

        if (session?.DatLich == null || session.DaHoanThanhNghiemThu || session.GioVaoGiaoVien == null)
            return false;

        var booking = session.DatLich;
        if (booking.TrangThai != TrangThaiDatLich.DaDat && booking.TrangThai != TrangThaiDatLich.DangDienRa)
            return false;
        if (booking.YeuCauHuyBuoi != null && booking.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi)
            return false;

        var slot = booking.LichRanhGiaoVien;
        if (slot == null) return false;

        // Tái kiểm tra ngay sau khi load DB để chống race condition với Rejoin hoặc trường hợp cả hai cùng rời phòng
        var latestState = ParseSystemState(session.GhiChuBuoiHoc);
        if (!latestState.TeacherLeaveUtc.HasValue)
            return false;
        if (latestState.StudentLeaveUtc.HasValue || latestState.StudentAbsent)
            return false;

        var gvLeftUtc = AsUtc(latestState.TeacherLeaveUtc.Value);
        var startUtc = AsUtc(slot.ThoiGianBatDau);
        var endUtc = AsUtc(slot.ThoiGianKetThuc);
        var now = DateTime.UtcNow;
        var requiredAt = GetRequiredCompletionUtc(startUtc, endUtc);
        if (gvLeftUtc >= requiredAt)
        {
            if (latestState.TeacherLeaveUtc.HasValue || latestState.TeacherUnloadUtc.HasValue || latestState.TeacherAbsent)
            {
                session.GhiChuBuoiHoc = WithSystemState(session.GhiChuBuoiHoc, latestState with
                {
                    TeacherLeaveUtc = null,
                    TeacherUnloadUtc = null,
                    TeacherAbsent = false
                });
                await db.SaveChangesAsync(ct);
            }
            return false;
        }

        var effectiveLeaveStart = gvLeftUtc < startUtc ? startUtc : gvLeftUtc;
        var totalLeaveSec = latestState.TeacherLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveLeaveStart).TotalSeconds);
        var missedClassEnd = bypassLeaveDurationCheck && now >= endUtc;
        if (!missedClassEnd && totalLeaveSec < MaxTemporaryLeaveSeconds)
            return false;

        var studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
        var teacherUserId = slot.HoSoGiaoVien?.MaNguoiDung ?? 0;
        var actorUserId = teacherUserId > 0 ? teacherUserId : studentUserId;
        if (actorUserId <= 0) return false;

        var halfTime = AsUtc(slot.ThoiGianBatDau) + TimeSpan.FromTicks((slot.ThoiGianKetThuc - slot.ThoiGianBatDau).Ticks / 2);
        bool isBeforeHalf = gvLeftUtc < halfTime;
        decimal refundAmount = isBeforeHalf
            ? booking.GiaTien
            : Math.Round(booking.GiaTien * 0.85m, 0, MidpointRounding.AwayFromZero);
        var refundPercent = isBeforeHalf ? 100 : 85;
        var lyDo = isBeforeHalf
            ? $"Giáo viên rời phòng dạy quá {MaxTemporaryLeaveMinutes} phút (trước 50% thời lượng): hoàn 100% học phí cho học sinh."
            : $"Giáo viên rời phòng dạy quá {MaxTemporaryLeaveMinutes} phút (từ 50% thời lượng trở đi): hoàn 85% học phí cho học sinh, tất toán phần còn lại.";

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var existingCancel = booking.YeuCauHuyBuoi;
        var prevCancelUser = existingCancel?.MaNguoiDungHuy ?? 0;
        var prevCancelTime = existingCancel?.ThoiGianHuy ?? DateTime.UtcNow;
        var prevCancelReason = existingCancel?.LyDoHuy;
        var prevRefundAmount = existingCancel?.SoTienDuocHoan ?? 0;
        var prevDungHan = existingCancel?.DungHan ?? false;
        var prevTrangThai = existingCancel?.TrangThai ?? TrangThaiYeuCauHuy.TuChoi;
        var prevNguoiDuyet = existingCancel?.NguoiDuyet;
        var prevDaDuyet = existingCancel?.DaDuyet ?? false;

        try
        {
            YeuCauHuyBuoi yc;
            if (existingCancel != null)
            {
                yc = existingCancel;
                yc.MaNguoiDungHuy = actorUserId;
                yc.ThoiGianHuy = now;
                yc.LyDoHuy = lyDo;
                yc.SoTienDuocHoan = refundAmount;
                yc.DungHan = isBeforeHalf;
                yc.TrangThai = TrangThaiYeuCauHuy.DaDuyet;
                yc.DaDuyet = true;
                yc.NguoiDuyet = null;
            }
            else
            {
                yc = new YeuCauHuyBuoi
                {
                    MaDatLich = booking.MaDatLich,
                    MaNguoiDungHuy = actorUserId,
                    ThoiGianHuy = now,
                    LyDoHuy = lyDo,
                    SoTienDuocHoan = refundAmount,
                    DungHan = isBeforeHalf,
                    TrangThai = TrangThaiYeuCauHuy.DaDuyet,
                    DaDuyet = true,
                    NguoiDuyet = null
                };
                db.YeuCauHuyBuois.Add(yc);
            }

            await db.SaveChangesAsync(ct);

            var refundResult = await walletService.HoanTienHuyLichAsync(
                yc.MaYeuCauHuy,
                booking.MaDatLich,
                refundAmount,
                ct,
                lyDoMoTa: $"Hoàn {refundPercent}% ({refundAmount:N0}đ) do giáo viên rời phòng quá {MaxTemporaryLeaveMinutes} phút [DatLich:#{booking.MaDatLich}] [YeuCauHuy:#{yc.MaYeuCauHuy}]");
            if (!refundResult.Success)
            {
                if (tx != null)
                {
                    await tx.RollbackAsync(CancellationToken.None);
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
                    await db.SaveChangesAsync(CancellationToken.None);
                }

                logger.LogWarning("Không thể tự động hoàn tiền vi phạm GV rời phòng #{SessionId}: {Reason}", sessionId, refundResult.Message);
                return false;
            }

            booking.TrangThai = TrangThaiDatLich.DaHuy;
            booking.NguoiHuy = actorUserId;
            slot.TrangThai = TrangThaiLichRanh.DaHuy;
            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();

            session.TrangThai = TrangThaiPhienHoc.VangMat;
            var cleanNote = StripSystemTags(session.GhiChuBuoiHoc);
            var violationNote = $"Giáo viên rời phòng dạy quá {MaxTemporaryLeaveMinutes} phút (vi phạm), hệ thống tự động hủy ca và hoàn {refundPercent}% học phí cho học sinh.";
            var mergedNote = string.IsNullOrWhiteSpace(cleanNote)
                ? violationNote
                : $"{cleanNote} | {violationNote}";
            session.GhiChuBuoiHoc = mergedNote.Length > 500 ? mergedNote[..500] : mergedNote;

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            var subjectName = slot.MonHoc?.TenMonHoc ?? "môn học";
            if (studentUserId > 0)
            {
                await SafeNotifyAsync(studentUserId,
                    $"Hoàn {refundPercent}% học phí do giáo viên rời phòng quá {MaxTemporaryLeaveMinutes} phút",
                    $"Buổi học {subjectName} (#{booking.MaDatLich}) đã tự động đóng do giáo viên rời phòng quá {MaxTemporaryLeaveMinutes} phút. Hệ thống đã hoàn {refundAmount:N0}đ ({refundPercent}%) vào ví của bạn.");
            }
            if (teacherUserId > 0)
            {
                await SafeNotifyAsync(teacherUserId,
                    $"Ca dạy bị đóng do rời phòng quá {MaxTemporaryLeaveMinutes} phút",
                    $"Buổi dạy {subjectName} (#{booking.MaDatLich}) đã bị đóng và ghi nhận vi phạm do bạn rời phòng quá {MaxTemporaryLeaveMinutes} phút. Hệ thống đã hoàn {refundPercent}% ({refundAmount:N0}đ) cho học sinh.");
            }

            return true;
        }
        catch (Exception ex)
        {
            if (tx != null) await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            logger.LogError(ex, "Lỗi tự động xử lý vi phạm GV rời phòng #{SessionId}", sessionId);
            return false;
        }
    }

    public async Task<Tv4ServiceResult<ReviewDto>> CreateReviewAsync(int maHoSoHocSinh, CreateReviewRequest request, CancellationToken ct = default)
    {
        if (request.SoSao is < 1 or > 5)
            return Tv4ServiceResult<ReviewDto>.Fail("Số sao đánh giá phải nằm trong khoảng từ 1 đến 5.", 400);

        var booking = await db.DatLichs
            .Include(d => d.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(d => d.PhienHoc1V1)
            .Include(d => d.DanhGia)
            .FirstOrDefaultAsync(d => d.MaDatLich == request.MaDatLich, ct);

        if (booking == null)
            return Tv4ServiceResult<ReviewDto>.Fail("Không tìm thấy lịch học cần đánh giá.", 404);
        if (booking.MaHoSoHocSinh != maHoSoHocSinh)
            return Tv4ServiceResult<ReviewDto>.Fail("Bạn chỉ có thể đánh giá buổi học của chính mình.", 403);
        if (booking.TrangThai != TrangThaiDatLich.HoanThanh)
            return Tv4ServiceResult<ReviewDto>.Fail("Chỉ được đánh giá sau khi buổi học đã hoàn thành.", 400);
        if (booking.PhienHoc1V1 == null || booking.PhienHoc1V1.GioVaoGiaoVien == null)
            return Tv4ServiceResult<ReviewDto>.Fail("Chỉ được đánh giá những buổi học có giáo viên tham gia giảng dạy.", 400);
        if (booking.PhienHoc1V1.GioVaoHocSinh == null)
            return Tv4ServiceResult<ReviewDto>.Fail("Bạn chưa điểm danh tham gia buổi học này nên không thể gửi đánh giá.", 400);

        var sessionState = ParseSystemState(booking.PhienHoc1V1.GhiChuBuoiHoc);
        if (sessionState.StudentAbsent || sessionState.StudentDropped)
            return Tv4ServiceResult<ReviewDto>.Fail("Bạn không thể đánh giá buổi học đã vắng mặt hoặc rời phòng bỏ dở quá quy định.", 400);

        if (booking.DanhGia != null)
            return Tv4ServiceResult<ReviewDto>.Fail("Bạn đã đánh giá buổi học này trước đó rồi.", 409);

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        DanhGia? review = null;
        bool reviewSaved = false;
        var teacher = booking.LichRanhGiaoVien?.HoSoGiaoVien;

        try
        {
            review = new DanhGia
            {
                MaDatLich = booking.MaDatLich,
                SoSao = request.SoSao,
                BinhLuan = request.BinhLuan?.Trim(),
                NgayDanhGia = DateTime.UtcNow
            };
            db.DanhGias.Add(review);
            await db.SaveChangesAsync(ct);
            reviewSaved = true;

            // Cập nhật lại điểm trung bình DanhGiaTB trên HoSoGiaoVien (retry khi nhiều HS đánh giá đồng thời)
            if (teacher != null)
            {
                const int maxAttempts = 3;
                for (var attempt = 1; ; attempt++)
                {
                    var avg = await db.DanhGias
                        .Where(r => r.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien)
                        .AverageAsync(r => (double)r.SoSao, ct);
                    teacher.DanhGiaTB = Math.Round(avg, 2);
                    if (!db.Database.IsRelational()) teacher.RowVersion = NextRowVersion();

                    try
                    {
                        await db.SaveChangesAsync(ct);
                        break;
                    }
                    catch (DbUpdateConcurrencyException) when (attempt < maxAttempts)
                    {
                        await db.Entry(teacher).ReloadAsync(ct);
                    }
                }
            }

            if (tx != null) await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            if (tx != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
            }
            else if (reviewSaved && review != null)
            {
                if (teacher != null && db.Entry(teacher).State == EntityState.Modified)
                    db.Entry(teacher).State = EntityState.Unchanged;
                db.DanhGias.Remove(review);
                await db.SaveChangesAsync(CancellationToken.None);
            }
            logger.LogWarning(ex, "Xung đột cập nhật điểm đánh giá giáo viên cho đặt lịch #{BookingId}", request.MaDatLich);
            return Tv4ServiceResult<ReviewDto>.Fail("Hệ thống đang bận cập nhật điểm đánh giá, vui lòng thử lại sau.", 409);
        }
        catch (DbUpdateException ex)
        {
            if (tx != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
            }
            else if (reviewSaved && review != null)
            {
                if (teacher != null && db.Entry(teacher).State == EntityState.Modified)
                    db.Entry(teacher).State = EntityState.Unchanged;
                db.DanhGias.Remove(review);
                await db.SaveChangesAsync(CancellationToken.None);
            }
            logger.LogWarning(ex, "Xung đột khi lưu đánh giá cho đặt lịch #{BookingId}", request.MaDatLich);
            return reviewSaved
                ? Tv4ServiceResult<ReviewDto>.Fail("Không thể cập nhật đánh giá lúc này, vui lòng thử lại.", 409)
                : Tv4ServiceResult<ReviewDto>.Fail("Bạn đã đánh giá buổi học này trước đó rồi.", 409);
        }
        catch (Exception ex)
        {
            if (tx != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
            }
            else if (reviewSaved && review != null)
            {
                if (teacher != null && db.Entry(teacher).State == EntityState.Modified)
                    db.Entry(teacher).State = EntityState.Unchanged;
                db.DanhGias.Remove(review);
                await db.SaveChangesAsync(CancellationToken.None);
            }
            logger.LogError(ex, "Lỗi lưu đánh giá cho đặt lịch #{BookingId}", request.MaDatLich);
            return Tv4ServiceResult<ReviewDto>.Fail("Không thể gửi đánh giá lúc này.", 500);
        }

        if (teacher != null)
        {
            await SafeNotifyAsync(teacher.MaNguoiDung,
                $"Bạn nhận được đánh giá {request.SoSao} sao mới",
                $"Học sinh {booking.HoSoHocSinh?.NguoiDung?.HoTen} vừa đánh giá {request.SoSao}/5 sao cho buổi học {booking.LichRanhGiaoVien?.MonHoc?.TenMonHoc}.");
        }

        review.DatLich = booking;
        return Tv4ServiceResult<ReviewDto>.Ok(
            MapReview(review),
            "Cảm ơn bạn đã gửi đánh giá cho buổi học!",
            201);
    }

    public async Task<List<ReviewDto>> GetTeacherReviewsAsync(int maHoSoGiaoVien, CancellationToken ct = default)
    {
        var items = await db.DanhGias
            .AsNoTracking()
            .Include(r => r.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(r => r.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(r => r.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Where(r => r.DatLich != null && r.DatLich.LichRanhGiaoVien != null && r.DatLich.LichRanhGiaoVien.MaHoSoGiaoVien == maHoSoGiaoVien)
            .OrderByDescending(r => r.NgayDanhGia)
            .ToListAsync(ct);

        return items.Select(MapReview).ToList();
    }

    public async Task<List<ReviewDto>> GetAdminReviewsAsync(
        int? maDatLich = null,
        int? teacherId = null,
        int? studentId = null,
        int? minStars = null,
        int? maxStars = null,
        CancellationToken ct = default)
    {
        var query = db.DanhGias
            .AsNoTracking()
            .Include(r => r.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(r => r.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(r => r.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .AsQueryable();

        if (maDatLich.HasValue)
            query = query.Where(r => r.MaDatLich == maDatLich.Value);
        if (teacherId.HasValue)
            query = query.Where(r => r.DatLich != null && r.DatLich.LichRanhGiaoVien != null && r.DatLich.LichRanhGiaoVien.MaHoSoGiaoVien == teacherId.Value);
        if (studentId.HasValue)
            query = query.Where(r => r.DatLich != null && r.DatLich.MaHoSoHocSinh == studentId.Value);
        if (minStars.HasValue)
            query = query.Where(r => r.SoSao >= minStars.Value);
        if (maxStars.HasValue)
            query = query.Where(r => r.SoSao <= maxStars.Value);

        var items = await query
            .OrderByDescending(r => r.NgayDanhGia)
            .ToListAsync(ct);

        return items.Select(MapReview).ToList();
    }

    private enum LeaveSettlementKind
    {
        None,
        BothLeft,
        TeacherOnlyLeft,
        StudentOnlyLeft
    }

    private static (LeaveSettlementKind Kind, DateTime? TriggerUtc, bool BypassDurationCheck) EvaluateLeaveSettlementCandidate(
        PhienHoc1V1 session,
        SessionSystemState state,
        DateTime now,
        bool forBackgroundJob)
    {
        var slot = session.DatLich?.LichRanhGiaoVien;
        if (slot == null || session.DaHoanThanhNghiemThu)
            return (LeaveSettlementKind.None, null, false);

        var startUtc = AsUtc(slot.ThoiGianBatDau);
        var endUtc = AsUtc(slot.ThoiGianKetThuc);
        var requiredAt = GetRequiredCompletionUtc(startUtc, endUtc);

        var hsUnloadUtc = AsUtc(state.StudentUnloadUtc);
        var gvUnloadUtc = AsUtc(state.TeacherUnloadUtc);
        var hsPendingUnload = !state.StudentLeaveUtc.HasValue
            && hsUnloadUtc.HasValue
            && (now - hsUnloadUtc.Value).TotalSeconds >= UnloadGraceSeconds;
        var gvPendingUnload = !state.TeacherLeaveUtc.HasValue
            && gvUnloadUtc.HasValue
            && (now - gvUnloadUtc.Value).TotalSeconds >= UnloadGraceSeconds;

        var gvOut = state.TeacherLeaveUtc.HasValue || state.TeacherAbsent;
        var hsOut = state.StudentLeaveUtc.HasValue || state.StudentAbsent;
        var effectiveGvLeftUtc = AsUtc(state.TeacherLeaveUtc) ?? (state.TeacherAbsent ? startUtc : (DateTime?)null);
        var effectiveHsLeftUtc = AsUtc(state.StudentLeaveUtc) ?? (state.StudentAbsent ? startUtc : (DateTime?)null);

        if (session.GioVaoGiaoVien.HasValue && session.GioVaoHocSinh.HasValue && gvOut && hsOut)
        {
            var gvEligible = effectiveGvLeftUtc.HasValue && effectiveGvLeftUtc.Value < requiredAt;
            var hsEligible = effectiveHsLeftUtc.HasValue && effectiveHsLeftUtc.Value < requiredAt;
            if (!gvEligible && !hsEligible)
                return (LeaveSettlementKind.None, null, false);

            if (gvEligible && hsEligible)
            {
                // Luôn xét theo bộ đếm của người rời đi trước
                var teacherFirst = effectiveGvLeftUtc!.Value <= effectiveHsLeftUtc!.Value;
                if (teacherFirst)
                {
                    var effectiveStart = effectiveGvLeftUtc.Value < startUtc ? startUtc : effectiveGvLeftUtc.Value;
                    var totalSec = state.TeacherLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveStart).TotalSeconds);
                    var missedEnd = now >= endUtc;
                    return (totalSec >= MaxTemporaryLeaveSeconds || missedEnd)
                        ? (LeaveSettlementKind.BothLeft, effectiveGvLeftUtc.Value, missedEnd)
                        : (LeaveSettlementKind.None, null, false);
                }
                else
                {
                    var effectiveStart = effectiveHsLeftUtc!.Value < startUtc ? startUtc : effectiveHsLeftUtc.Value;
                    var totalSec = state.StudentLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveStart).TotalSeconds);
                    var missedEnd = now >= endUtc;
                    var pastInitialWindow = now >= startUtc.AddMinutes(MaxTemporaryLeaveMinutes);
                    return ((pastInitialWindow && totalSec >= MaxTemporaryLeaveSeconds) || missedEnd)
                        ? (LeaveSettlementKind.BothLeft, effectiveHsLeftUtc.Value, missedEnd)
                        : (LeaveSettlementKind.None, null, false);
                }
            }

            if (gvEligible)
            {
                var effectiveStart = effectiveGvLeftUtc!.Value < startUtc ? startUtc : effectiveGvLeftUtc.Value;
                var totalSec = state.TeacherLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveStart).TotalSeconds);
                var missedEnd = now >= endUtc;
                if (totalSec >= MaxTemporaryLeaveSeconds || missedEnd)
                    return (LeaveSettlementKind.TeacherOnlyLeft, effectiveGvLeftUtc.Value, missedEnd);
            }

            if (hsEligible)
            {
                var effectiveStart = effectiveHsLeftUtc!.Value < startUtc ? startUtc : effectiveHsLeftUtc.Value;
                var totalSec = state.StudentLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveStart).TotalSeconds);
                if (now >= startUtc.AddMinutes(MaxTemporaryLeaveMinutes) && totalSec >= MaxTemporaryLeaveSeconds)
                    return (LeaveSettlementKind.StudentOnlyLeft, effectiveHsLeftUtc.Value, false);
            }

            return (LeaveSettlementKind.None, null, false);
        }

        if (gvOut && !hsOut && session.GioVaoGiaoVien.HasValue && effectiveGvLeftUtc.HasValue && effectiveGvLeftUtc.Value < requiredAt)
        {
            if (forBackgroundJob && hsPendingUnload)
                return (LeaveSettlementKind.None, null, false);

            var effectiveStart = effectiveGvLeftUtc.Value < startUtc ? startUtc : effectiveGvLeftUtc.Value;
            var totalSec = state.TeacherLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveStart).TotalSeconds);
            var missedEnd = now >= endUtc;
            if (totalSec >= MaxTemporaryLeaveSeconds || missedEnd)
                return (LeaveSettlementKind.TeacherOnlyLeft, effectiveGvLeftUtc.Value, missedEnd);
        }

        if (hsOut && !gvOut && session.GioVaoGiaoVien.HasValue && session.GioVaoHocSinh.HasValue && effectiveHsLeftUtc.HasValue && effectiveHsLeftUtc.Value < requiredAt)
        {
            if (forBackgroundJob && gvPendingUnload)
                return (LeaveSettlementKind.None, null, false);

            var effectiveStart = effectiveHsLeftUtc.Value < startUtc ? startUtc : effectiveHsLeftUtc.Value;
            var totalSec = state.StudentLeaveAccumulatedSeconds + Math.Max(0, (now - effectiveStart).TotalSeconds);
            if (now >= startUtc.AddMinutes(MaxTemporaryLeaveMinutes) && totalSec >= MaxTemporaryLeaveSeconds)
                return (LeaveSettlementKind.StudentOnlyLeft, effectiveHsLeftUtc.Value, false);
        }

        return (LeaveSettlementKind.None, null, false);
    }

    // Caller must hold TutoringConcurrencyLocks.GetBookingLock(maDatLich)
    private async Task<bool> AutoCloseBothLeftViolationInternalAsync(int sessionId, CancellationToken ct)
    {
        var session = await db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == sessionId, ct);

        if (session?.DatLich == null || session.DaHoanThanhNghiemThu)
            return false;
        if (!session.GioVaoGiaoVien.HasValue || !session.GioVaoHocSinh.HasValue)
            return false;

        var booking = session.DatLich;
        if (booking.TrangThai != TrangThaiDatLich.DaDat && booking.TrangThai != TrangThaiDatLich.DangDienRa)
            return false;
        if (booking.YeuCauHuyBuoi != null && booking.YeuCauHuyBuoi.TrangThai != TrangThaiYeuCauHuy.TuChoi)
            return false;

        var slot = booking.LichRanhGiaoVien;
        if (slot == null) return false;

        // Tái kiểm tra ngay sau khi tải DB để chống race condition nếu 1 bên vừa quay lại
        var latestState = ParseSystemState(session.GhiChuBuoiHoc);
        var gvOut = latestState.TeacherLeaveUtc.HasValue || latestState.TeacherAbsent;
        var hsOut = latestState.StudentLeaveUtc.HasValue || latestState.StudentAbsent;
        if (!gvOut || !hsOut)
            return false;

        var startUtc = AsUtc(slot.ThoiGianBatDau);
        var endUtc = AsUtc(slot.ThoiGianKetThuc);
        var requiredAt = GetRequiredCompletionUtc(startUtc, endUtc);
        var gvLeftUtc = AsUtc(latestState.TeacherLeaveUtc) ?? startUtc;
        var hsLeftUtc = AsUtc(latestState.StudentLeaveUtc) ?? startUtc;
        if (gvLeftUtc >= requiredAt || hsLeftUtc >= requiredAt)
            return false;

        var studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
        var teacherUserId = slot.HoSoGiaoVien?.MaNguoiDung ?? 0;
        var actorUserId = studentUserId > 0 ? studentUserId : teacherUserId;
        if (actorUserId <= 0) return false;

        var now = DateTime.UtcNow;
        var lyDo = $"Cả giáo viên và học sinh đều rời phòng học quá thời hạn quy định ({MaxTemporaryLeaveMinutes} phút), hệ thống tự động đóng ca và hoàn 100% học phí cho học sinh.";

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var existingCancel = booking.YeuCauHuyBuoi;
        var prevCancelUser = existingCancel?.MaNguoiDungHuy ?? 0;
        var prevCancelTime = existingCancel?.ThoiGianHuy ?? DateTime.UtcNow;
        var prevCancelReason = existingCancel?.LyDoHuy;
        var prevRefundAmount = existingCancel?.SoTienDuocHoan ?? 0;
        var prevDungHan = existingCancel?.DungHan ?? false;
        var prevTrangThai = existingCancel?.TrangThai ?? TrangThaiYeuCauHuy.TuChoi;
        var prevNguoiDuyet = existingCancel?.NguoiDuyet;
        var prevDaDuyet = existingCancel?.DaDuyet ?? false;

        try
        {
            YeuCauHuyBuoi yc;
            if (existingCancel != null)
            {
                yc = existingCancel;
                yc.MaNguoiDungHuy = actorUserId;
                yc.ThoiGianHuy = now;
                yc.LyDoHuy = lyDo;
                yc.SoTienDuocHoan = booking.GiaTien;
                yc.DungHan = true;
                yc.TrangThai = TrangThaiYeuCauHuy.DaDuyet;
                yc.DaDuyet = true;
                yc.NguoiDuyet = null;
            }
            else
            {
                yc = new YeuCauHuyBuoi
                {
                    MaDatLich = booking.MaDatLich,
                    MaNguoiDungHuy = actorUserId,
                    ThoiGianHuy = now,
                    LyDoHuy = lyDo,
                    SoTienDuocHoan = booking.GiaTien,
                    DungHan = true,
                    TrangThai = TrangThaiYeuCauHuy.DaDuyet,
                    DaDuyet = true,
                    NguoiDuyet = null
                };
                db.YeuCauHuyBuois.Add(yc);
            }

            await db.SaveChangesAsync(ct);

            var refundDesc = $"Hoàn 100% ({booking.GiaTien:N0}đ) do cả giáo viên và học sinh đều rời phòng học quá {MaxTemporaryLeaveMinutes} phút [DatLich:#{booking.MaDatLich}] [YeuCauHuy:#{yc.MaYeuCauHuy}]";
            var refundResult = await walletService.HoanTienHuyLichAsync(yc.MaYeuCauHuy, booking.MaDatLich, booking.GiaTien, ct, lyDoMoTa: refundDesc);
            if (!refundResult.Success)
            {
                if (tx != null)
                {
                    await tx.RollbackAsync(CancellationToken.None);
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
                    await db.SaveChangesAsync(CancellationToken.None);
                }

                logger.LogWarning("Không thể tự động hoàn tiền ca cả hai rời phòng #{SessionId}: {Reason}", sessionId, refundResult.Message);
                return false;
            }

            booking.TrangThai = TrangThaiDatLich.DaHuy;
            booking.NguoiHuy = actorUserId;
            slot.TrangThai = TrangThaiLichRanh.DaHuy;
            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();

            session.TrangThai = TrangThaiPhienHoc.VangMat;
            var cleanNote = StripSystemTags(session.GhiChuBuoiHoc);
            var mergedNote = string.IsNullOrWhiteSpace(cleanNote) ? lyDo : $"{cleanNote} | {lyDo}";
            session.GhiChuBuoiHoc = mergedNote.Length > 500 ? mergedNote[..500] : mergedNote;

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            var subjectName = slot.MonHoc?.TenMonHoc ?? "môn học";
            if (studentUserId > 0)
            {
                await SafeNotifyAsync(studentUserId,
                    "Buổi học đã đóng do cả hai bên rời phòng",
                    $"Buổi học {subjectName} (#{booking.MaDatLich}) đã tự động đóng do cả giáo viên và học sinh đều rời phòng và không quay lại trước khi hết thời hạn chờ. Hệ thống đã hoàn {booking.GiaTien:N0}đ vào ví của bạn.");
            }
            if (teacherUserId > 0)
            {
                await SafeNotifyAsync(teacherUserId,
                    "Ca dạy đã đóng do cả hai bên rời phòng",
                    $"Ca dạy {subjectName} (#{booking.MaDatLich}) đã tự động đóng do cả giáo viên và học sinh đều rời phòng và không quay lại trước khi hết thời hạn chờ. Học phí đã được hoàn 100% về ví học sinh.");
            }

            return true;
        }
        catch (Exception ex)
        {
            if (tx != null) await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            logger.LogError(ex, "Lỗi đóng ca cả hai đều rời phòng #{SessionId}", sessionId);
            return false;
        }
    }
}
