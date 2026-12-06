using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// Dịch vụ Chính sách hủy buổi học, Yêu cầu hủy buổi (Option A: luôn qua Admin duyệt theo UML 3.7 & 5.3)
/// và Hoàn tiền / Quyết toán (Module 7 — TV4).
/// </summary>
public sealed class CancellationService(
    ApplicationDbContext db,
    IWalletService walletService,
    INotificationService notificationService,
    ILogger<CancellationService> logger) : ICancellationService
{
    private static byte[] NextRowVersion() => Guid.NewGuid().ToByteArray().Take(8).ToArray();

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

    private static DateTime AsUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? dt) =>
        dt.HasValue ? AsUtc(dt.Value) : null;

    private static CancelPolicyDto MapPolicy(ChinhSachHuy p) => new(
        p.MaChinhSachHuy,
        p.TenChinhSach,
        p.SoGioTruocBuoiHoc,
        p.TiLeHoanTien,
        p.MoTa,
        AsUtc(p.HieuLucTu),
        p.TrangThai);

    private static CancellationDto MapCancellation(YeuCauHuyBuoi y, string requesterName, ChinhSachHuy? fallbackPolicy = null)
    {
        var d = y.DatLich!;
        var slot = d.LichRanhGiaoVien;
        var policy = d.ChinhSachHuy ?? fallbackPolicy;
        return new CancellationDto(
            y.MaYeuCauHuy,
            y.MaDatLich,
            slot?.MonHoc?.TenMonHoc ?? "Môn học",
            d.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            slot?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên",
            requesterName,
            AsUtc(slot?.ThoiGianBatDau ?? d.ThoiGianDat),
            AsUtc(y.ThoiGianHuy),
            y.LyDoHuy,
            d.GiaTien,
            y.SoTienDuocHoan,
            y.DungHan,
            y.TrangThai.ToString(),
            y.HoanTien != null && y.HoanTien.TrangThai,
            AsUtc(y.HoanTien?.NgayHoanTien),
            policy?.SoGioTruocBuoiHoc ?? 48,
            policy?.TiLeHoanTien ?? 1.0,
            policy?.TenChinhSach,
            d.PhienHoc1V1?.MaPhienHoc);
    }

    private async Task<string> GetRequesterNameAsync(YeuCauHuyBuoi y, CancellationToken ct)
    {
        var d = y.DatLich;
        if (d?.HoSoHocSinh?.MaNguoiDung == y.MaNguoiDungHuy && !string.IsNullOrEmpty(d.HoSoHocSinh.NguoiDung?.HoTen))
            return d.HoSoHocSinh.NguoiDung.HoTen;
        if (d?.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == y.MaNguoiDungHuy && !string.IsNullOrEmpty(d.LichRanhGiaoVien.HoSoGiaoVien.NguoiDung?.HoTen))
            return d.LichRanhGiaoVien.HoSoGiaoVien.NguoiDung.HoTen;

        return await db.NguoiDungs
            .AsNoTracking()
            .Where(n => n.MaNguoiDung == y.MaNguoiDungHuy)
            .Select(n => n.HoTen)
            .FirstOrDefaultAsync(ct) ?? "Người dùng";
    }

    public async Task<CancelPolicyDto> GetActivePolicyAsync(CancellationToken ct = default)
    {
        var policy = await db.ChinhSachHuys
            .AsNoTracking()
            .Where(x => x.TrangThai)
            .OrderByDescending(x => x.HieuLucTu)
            .ThenByDescending(x => x.MaChinhSachHuy)
            .FirstOrDefaultAsync(ct);

        if (policy != null)
            return MapPolicy(policy);

        var defaults = new ChinhSachHuy();
        return new CancelPolicyDto(
            0,
            defaults.TenChinhSach,
            defaults.SoGioTruocBuoiHoc,
            defaults.TiLeHoanTien,
            defaults.MoTa,
            DateTime.UtcNow,
            true);
    }

    public async Task<List<CancelPolicyDto>> GetPolicyHistoryAsync(CancellationToken ct = default)
    {
        var policies = await db.ChinhSachHuys
            .AsNoTracking()
            .OrderByDescending(x => x.TrangThai)
            .ThenByDescending(x => x.HieuLucTu)
            .ThenByDescending(x => x.MaChinhSachHuy)
            .ToListAsync(ct);

        return policies.Select(MapPolicy).ToList();
    }

    public async Task<Tv4ServiceResult<CancelPolicyDto>> UpdatePolicyAsync(UpdateCancelPolicyRequest request, CancellationToken ct = default)
    {
        var tenChinhSach = (request.TenChinhSach ?? string.Empty).Trim();
        if (tenChinhSach.Length < 3)
            return Tv4ServiceResult<CancelPolicyDto>.Fail("Tên chính sách hủy tối thiểu 3 ký tự.", 400);
        if (request.SoGioTruocBuoiHoc is < 1 or > 720)
            return Tv4ServiceResult<CancelPolicyDto>.Fail("Số giờ báo trước phải nằm trong khoảng từ 1 đến 720 giờ.", 400);
        if (double.IsNaN(request.TiLeHoanTien) || double.IsInfinity(request.TiLeHoanTien) || request.TiLeHoanTien < 0.0 || request.TiLeHoanTien > 1.0)
            return Tv4ServiceResult<CancelPolicyDto>.Fail("Tỷ lệ hoàn tiền phải nằm trong khoảng từ 0.0 (0%) đến 1.0 (100%).", 400);

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        try
        {
            var oldPolicies = await db.ChinhSachHuys.Where(x => x.TrangThai).ToListAsync(ct);
            foreach (var old in oldPolicies)
                old.TrangThai = false;

            var newPolicy = new ChinhSachHuy
            {
                TenChinhSach = tenChinhSach,
                SoGioTruocBuoiHoc = request.SoGioTruocBuoiHoc,
                TiLeHoanTien = request.TiLeHoanTien,
                MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim(),
                HieuLucTu = DateTime.UtcNow,
                TrangThai = true
            };
            db.ChinhSachHuys.Add(newPolicy);
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return Tv4ServiceResult<CancelPolicyDto>.Ok(MapPolicy(newPolicy), "Đã ban hành phiên bản Chính sách hủy mới.", 201);
        }
        catch (Exception ex)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            logger.LogError(ex, "Lỗi ban hành phiên bản chính sách hủy mới");
            return Tv4ServiceResult<CancelPolicyDto>.Fail("Không thể cập nhật chính sách hủy lúc này.", 500);
        }
    }

    public async Task<Tv4ServiceResult<CancellationDto>> RequestCancellationAsync(int maNguoiDung, string role, CreateCancellationRequest request, CancellationToken ct = default)
    {
        var lyDoHuy = (request.LyDoHuy ?? string.Empty).Trim();
        if (lyDoHuy.Length < 5)
            return Tv4ServiceResult<CancellationDto>.Fail("Vui lòng nhập lý do hủy buổi học (tối thiểu 5 ký tự).", 400);

        CancellationDto dto;
        string msg;
        int studentUserId;
        int teacherUserId;
        string? subjectName;
        int bookingId;
        int cancelId;
        bool isStudent;
        bool isTeacher;
        bool isTeacherOrAdmin;
        bool dungHan;
        double tiLeHoan;
        decimal refundAmount;
        int policyHours;

        var bookingLock = TutoringConcurrencyLocks.GetBookingLock(request.MaDatLich);
        await bookingLock.WaitAsync(ct);
        try
        {
            var booking = await db.DatLichs
                .Include(d => d.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
                .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
                .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
                .Include(d => d.ChinhSachHuy)
                .Include(d => d.YeuCauHuyBuoi)
                .Include(d => d.PhienHoc1V1)
                .FirstOrDefaultAsync(d => d.MaDatLich == request.MaDatLich, ct);

            if (booking == null)
                return Tv4ServiceResult<CancellationDto>.Fail("Không tìm thấy lịch học cần hủy.", 404);

            isStudent = booking.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
            isTeacher = booking.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
            if (!isStudent && !isTeacher && role != Tv1Roles.Admin)
                return Tv4ServiceResult<CancellationDto>.Fail("Bạn không có quyền gửi yêu cầu hủy lịch học này.", 403);

            if (booking.TrangThai == TrangThaiDatLich.HoanThanh ||
                booking.TrangThai == TrangThaiDatLich.DaHuy ||
                booking.PhienHoc1V1?.DaHoanThanhNghiemThu == true)
                return Tv4ServiceResult<CancellationDto>.Fail("Buổi học đã hoàn thành hoặc đã hủy trước đó.", 400);

            var existingCancel = booking.YeuCauHuyBuoi;
            if (existingCancel != null &&
                existingCancel.TrangThai is TrangThaiYeuCauHuy.ChoDuyet or TrangThaiYeuCauHuy.DaDuyet)
                return Tv4ServiceResult<CancellationDto>.Fail("Buổi học này đã có yêu cầu hủy đang được xử lý hoặc đã được duyệt.", 409);

            var slotStart = AsUtc(booking.LichRanhGiaoVien?.ThoiGianBatDau ?? booking.ThoiGianDat);
            var slotEnd = AsUtc(booking.LichRanhGiaoVien?.ThoiGianKetThuc ?? slotStart.AddMinutes(90));
            var now = DateTime.UtcNow;

            // Chặn spam gửi lại yêu cầu hủy khi yêu cầu trước đã bị từ chối và đã vào cửa sổ mở phòng (-15 phút)
            if (existingCancel != null &&
                existingCancel.TrangThai == TrangThaiYeuCauHuy.TuChoi &&
                now >= slotStart.AddMinutes(-15))
            {
                return Tv4ServiceResult<CancellationDto>.Fail(
                    "Yêu cầu hủy của bạn đã bị quản trị viên từ chối trước đó, không thể gửi lại khi sắp đến giờ học.",
                    409);
            }

            if (isStudent && !isTeacher && role != Tv1Roles.Admin)
            {
                if (booking.TrangThai == TrangThaiDatLich.DangDienRa || slotStart <= now)
                    return Tv4ServiceResult<CancellationDto>.Fail("Không thể gửi yêu cầu hủy khi buổi học đang diễn ra hoặc đã bắt đầu.", 400);
            }
            else if (isTeacher && role != Tv1Roles.Admin)
            {
                if (slotEnd <= now)
                    return Tv4ServiceResult<CancellationDto>.Fail("Không thể gửi yêu cầu hủy khi buổi học đã kết thúc.", 400);
            }

            var policy = booking.ChinhSachHuy ?? await db.ChinhSachHuys
                .AsNoTracking()
                .Where(x => x.TrangThai)
                .OrderByDescending(x => x.HieuLucTu)
                .ThenByDescending(x => x.MaChinhSachHuy)
                .FirstOrDefaultAsync(ct) ?? new ChinhSachHuy();

            // Nếu giáo viên hoặc Admin chủ động hủy, học sinh luôn được hoàn 100%; nếu học sinh hủy, áp dụng mốc chính sách gắn với lịch đặt
            isTeacherOrAdmin = isTeacher || role == Tv1Roles.Admin;
            dungHan = isTeacherOrAdmin || policy.DuDieuKienHoan(slotStart, now);
            tiLeHoan = isTeacherOrAdmin ? 1.0 : (dungHan ? policy.TiLeHoanTien : 0.0);
            refundAmount = Math.Round(booking.GiaTien * (decimal)tiLeHoan, 0, MidpointRounding.AwayFromZero);

            // Phương án A (chuẩn UML 3.7 & 5.3): Tạo hoặc tái sử dụng (nếu trước đó bị TuChoi) YeuCauHuyBuoi ở trạng thái ChoDuyet
            YeuCauHuyBuoi yc;
            if (existingCancel != null)
            {
                yc = existingCancel;
                yc.MaNguoiDungHuy = maNguoiDung;
                yc.ThoiGianHuy = now;
                yc.LyDoHuy = lyDoHuy;
                yc.SoTienDuocHoan = refundAmount;
                yc.DungHan = dungHan;
                yc.TrangThai = TrangThaiYeuCauHuy.ChoDuyet;
                yc.DaDuyet = false;
                yc.NguoiDuyet = null;
            }
            else
            {
                yc = new YeuCauHuyBuoi
                {
                    MaDatLich = booking.MaDatLich,
                    MaNguoiDungHuy = maNguoiDung,
                    ThoiGianHuy = now,
                    LyDoHuy = lyDoHuy,
                    SoTienDuocHoan = refundAmount,
                    DungHan = dungHan,
                    TrangThai = TrangThaiYeuCauHuy.ChoDuyet,
                    DaDuyet = false
                };
                db.YeuCauHuyBuois.Add(yc);
            }

            await db.SaveChangesAsync(ct);

            if (yc.DatLich == null)
                yc.DatLich = booking;

            studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
            teacherUserId = booking.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung ?? 0;
            subjectName = booking.LichRanhGiaoVien?.MonHoc?.TenMonHoc;
            bookingId = booking.MaDatLich;
            cancelId = yc.MaYeuCauHuy;
            policyHours = policy.SoGioTruocBuoiHoc;

            dto = MapCancellation(yc, await GetRequesterNameAsync(yc, ct), policy);
            var refundPercent = Math.Round(tiLeHoan * 100, 1);
            msg = isTeacherOrAdmin
                ? $"Đã gửi yêu cầu hủy (Giáo viên/Quản trị viên chủ động hủy — hoàn 100%, dự kiến hoàn {refundAmount:N0}đ) chờ Admin phê duyệt."
                : dungHan
                    ? $"Đã gửi yêu cầu hủy đúng hạn (trước tối thiểu {policyHours} giờ, hoàn {refundPercent}%, dự kiến hoàn {refundAmount:N0}đ) chờ Admin phê duyệt."
                    : $"Đã gửi yêu cầu hủy muộn (dưới mốc {policyHours} giờ, hoàn {refundPercent}%, dự kiến hoàn {refundAmount:N0}đ) chờ Admin phê duyệt.";
        }
        finally
        {
            bookingLock.Release();
        }

        // Thông báo cho đối tác (giáo viên hoặc học sinh) và các Admin
        if (!isStudent && !isTeacher)
        {
            if (studentUserId > 0 && studentUserId != maNguoiDung)
            {
                await SafeNotifyAsync(studentUserId,
                    "Có yêu cầu hủy buổi học 1-1 mới",
                    $"Buổi học #{bookingId} ({subjectName}) vừa có yêu cầu hủy và đang chờ Admin xét duyệt.");
            }
            if (teacherUserId > 0 && teacherUserId != maNguoiDung)
            {
                await SafeNotifyAsync(teacherUserId,
                    "Có yêu cầu hủy buổi học 1-1 mới",
                    $"Buổi học #{bookingId} ({subjectName}) vừa có yêu cầu hủy và đang chờ Admin xét duyệt.");
            }
        }
        else
        {
            var counterpartyId = isStudent ? teacherUserId : studentUserId;
            if (counterpartyId > 0)
            {
                await SafeNotifyAsync(counterpartyId,
                    "Có yêu cầu hủy buổi học 1-1 mới",
                    $"Buổi học #{bookingId} ({subjectName}) vừa có yêu cầu hủy và đang chờ Admin xét duyệt.");
            }
        }

        var legacyAdminUserIds = await (
            from link in db.TaiKhoan_VaiTros.AsNoTracking()
            join r in db.VaiTros.AsNoTracking() on link.MaVaiTro equals r.MaVaiTro
            join user in db.NguoiDungs.AsNoTracking() on link.MaTaiKhoan equals user.MaTaiKhoan
            where r.TenVaiTro == Tv1Roles.Admin
            select user.MaNguoiDung)
            .ToListAsync(ct);

        var identityAdminUserIds = await (
            from user in db.Users.AsNoTracking()
            join link in db.UserRoles.AsNoTracking() on user.Id equals link.UserId
            join r in db.Roles.AsNoTracking() on link.RoleId equals r.Id
            where r.Name == Tv1Roles.Admin && user.MaNguoiDung.HasValue
            select user.MaNguoiDung!.Value)
            .ToListAsync(ct);

        var adminUserIds = legacyAdminUserIds
            .Concat(identityAdminUserIds)
            .Distinct()
            .ToList();

        var summaryPercent = Math.Round(tiLeHoan * 100, 1);
        var adminSummary = isTeacherOrAdmin
            ? $"Giáo viên/Quản trị viên chủ động hủy — hoàn 100%, dự kiến hoàn {refundAmount:N0}đ"
            : dungHan
                ? $"Đúng hạn >= {policyHours} giờ — hoàn {summaryPercent}%, dự kiến hoàn {refundAmount:N0}đ"
                : $"Quá hạn < {policyHours} giờ — hoàn {summaryPercent}%, dự kiến hoàn {refundAmount:N0}đ";

        foreach (var adminId in adminUserIds)
        {
            await SafeNotifyAsync(adminId,
                "Yêu cầu hủy buổi học chờ duyệt",
                $"Yêu cầu hủy #{cancelId} cho lịch #{bookingId} ({adminSummary}).");
        }

        return Tv4ServiceResult<CancellationDto>.Ok(dto, msg, 201);
    }

    public async Task<List<CancellationDto>> GetAllCancellationsAsync(string? statusFilter = null, CancellationToken ct = default)
    {
        var query = db.YeuCauHuyBuois
            .AsNoTracking()
            .Include(y => y.HoanTien)
            .Include(y => y.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(y => y.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(y => y.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(y => y.DatLich).ThenInclude(d => d!.ChinhSachHuy)
            .Include(y => y.DatLich).ThenInclude(d => d!.PhienHoc1V1)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(statusFilter) && Enum.TryParse<TrangThaiYeuCauHuy>(statusFilter, true, out var statusEnum))
            query = query.Where(y => y.TrangThai == statusEnum);

        var items = await query.OrderByDescending(y => y.ThoiGianHuy).ToListAsync(ct);
        if (items.Count == 0)
            return [];

        var requesterIds = items.Select(y => y.MaNguoiDungHuy).Distinct().ToList();
        var requesterNames = await db.NguoiDungs
            .AsNoTracking()
            .Where(n => requesterIds.Contains(n.MaNguoiDung))
            .ToDictionaryAsync(n => n.MaNguoiDung, n => n.HoTen, ct);

        var needsFallbackPolicy = items.Any(y => y.DatLich?.ChinhSachHuy == null);
        var fallbackPolicy = needsFallbackPolicy
            ? await db.ChinhSachHuys.AsNoTracking()
                .Where(x => x.TrangThai)
                .OrderByDescending(x => x.HieuLucTu)
                .ThenByDescending(x => x.MaChinhSachHuy)
                .FirstOrDefaultAsync(ct)
            : null;

        return items
            .Select(item => MapCancellation(
                item,
                requesterNames.GetValueOrDefault(item.MaNguoiDungHuy, "Người dùng"),
                fallbackPolicy))
            .ToList();
    }

    public async Task<Tv4ServiceResult<CancellationDto>> ReviewCancellationAsync(int adminUserId, int maYeuCauHuy, ReviewCancellationRequest request, CancellationToken ct = default)
    {
        var maDatLich = await db.YeuCauHuyBuois
            .AsNoTracking()
            .Where(y => y.MaYeuCauHuy == maYeuCauHuy)
            .Select(y => (int?)y.MaDatLich)
            .FirstOrDefaultAsync(ct);

        if (!maDatLich.HasValue)
            return Tv4ServiceResult<CancellationDto>.Fail("Không tìm thấy yêu cầu hủy buổi học.", 404);

        CancellationDto resultDto;
        string resultMsg;
        int notifyStudentUserId = 0;
        string? notifyStudentMsg = null;
        int notifyTeacherUserId = 0;
        string? notifyTeacherMsg = null;
        int notifyRejectUserId = 0;
        string? notifyRejectMsg = null;

        var bookingLock = TutoringConcurrencyLocks.GetBookingLock(maDatLich.Value);
        await bookingLock.WaitAsync(ct);
        try
        {
            var yc = await db.YeuCauHuyBuois
                .Include(y => y.HoanTien)
                .Include(y => y.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
                .Include(y => y.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
                .Include(y => y.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
                .Include(y => y.DatLich).ThenInclude(d => d!.ChinhSachHuy)
                .Include(y => y.DatLich).ThenInclude(d => d!.PhienHoc1V1)
                .FirstOrDefaultAsync(y => y.MaYeuCauHuy == maYeuCauHuy, ct);

            if (yc?.DatLich == null)
                return Tv4ServiceResult<CancellationDto>.Fail("Không tìm thấy yêu cầu hủy buổi học.", 404);

            // Reload để tránh đọc stale data nếu DbContext đã track bản ghi trước khi vào lock
            await db.Entry(yc).ReloadAsync(ct);
            await db.Entry(yc.DatLich).ReloadAsync(ct);
            if (yc.DatLich.LichRanhGiaoVien != null)
                await db.Entry(yc.DatLich.LichRanhGiaoVien).ReloadAsync(ct);
            if (yc.DatLich.PhienHoc1V1 != null)
                await db.Entry(yc.DatLich.PhienHoc1V1).ReloadAsync(ct);

            if (yc.TrangThai != TrangThaiYeuCauHuy.ChoDuyet)
                return Tv4ServiceResult<CancellationDto>.Fail("Yêu cầu hủy này đã được xử lý trước đó.", 409);

            if (request.Approve &&
                (yc.DatLich.TrangThai == TrangThaiDatLich.HoanThanh ||
                 yc.DatLich.TrangThai == TrangThaiDatLich.DaHuy ||
                 yc.DatLich.PhienHoc1V1?.DaHoanThanhNghiemThu == true))
            {
                return Tv4ServiceResult<CancellationDto>.Fail("Buổi học đã hoàn thành hoặc đã bị hủy trước đó, không thể xử lý yêu cầu hủy này.", 409);
            }

            var studentUserIdCheck = yc.DatLich.HoSoHocSinh?.MaNguoiDung ?? 0;
            if (request.Approve &&
                studentUserIdCheck > 0 &&
                yc.MaNguoiDungHuy == studentUserIdCheck &&
                yc.DatLich.PhienHoc1V1?.GioVaoHocSinh != null &&
                yc.DatLich.PhienHoc1V1?.GioVaoGiaoVien != null)
            {
                return Tv4ServiceResult<CancellationDto>.Fail(
                    "Hai bên đã điểm danh tham gia buổi học này, không thể duyệt hủy hoàn tiền cho học sinh.",
                    409);
            }

            var fallbackPolicy = yc.DatLich.ChinhSachHuy == null
                ? await db.ChinhSachHuys.AsNoTracking()
                    .Where(x => x.TrangThai)
                    .OrderByDescending(x => x.HieuLucTu)
                    .ThenByDescending(x => x.MaChinhSachHuy)
                    .FirstOrDefaultAsync(ct)
                : null;
            var effectivePolicy = yc.DatLich.ChinhSachHuy ?? fallbackPolicy ?? new ChinhSachHuy();
            var policyHours = effectivePolicy.SoGioTruocBuoiHoc;

            await using var tx = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(ct)
                : null;

            try
            {
                var booking = yc.DatLich;
                var slot = booking.LichRanhGiaoVien;
                var studentUserId = booking.HoSoHocSinh?.MaNguoiDung ?? 0;
                var teacherUserId = slot?.HoSoGiaoVien?.MaNguoiDung ?? 0;

                if (request.Approve)
                {
                    // Xử lý dòng tiền TRƯỚC khi đổi trạng thái: In-Memory (chế độ demo) không có transaction,
                    // nếu đổi trạng thái trước mà ví lỗi thì yêu cầu kẹt ở DaDuyet, lịch đã hủy nhưng chưa hoàn tiền.
                    WalletOperationResult walletRes;
                    if (yc.SoTienDuocHoan > 0)
                    {
                        string lyDoMoTa;
                        if (teacherUserId > 0 && yc.MaNguoiDungHuy == teacherUserId)
                            lyDoMoTa = $"Hoàn tiền do giáo viên hủy buổi học (#{booking.MaDatLich})";
                        else if (studentUserId > 0 && yc.MaNguoiDungHuy != studentUserId)
                            lyDoMoTa = $"Hoàn tiền do quản trị viên hủy buổi học (#{booking.MaDatLich})";
                        else if (yc.SoTienDuocHoan < booking.GiaTien)
                            lyDoMoTa = $"Hoàn một phần ({yc.SoTienDuocHoan:N0}đ) theo chính sách hủy buổi học (#{booking.MaDatLich})";
                        else
                            lyDoMoTa = $"Hoàn tiền theo chính sách hủy buổi học (#{booking.MaDatLich})";

                        walletRes = await walletService.HoanTienHuyLichAsync(yc.MaYeuCauHuy, booking.MaDatLich, yc.SoTienDuocHoan, ct, lyDoMoTa);
                    }
                    else
                    {
                        // Hoàn 0đ: Giải phóng khoản tạm giữ và quyết toán cho giáo viên theo chính sách hoa hồng
                        walletRes = await walletService.QuyetToanBuoiHocAsync(booking.MaDatLich, ct);
                    }

                    if (!walletRes.Success)
                    {
                        if (tx != null) await tx.RollbackAsync(ct);
                        return Tv4ServiceResult<CancellationDto>.Fail($"Lỗi xử lý dòng tiền hoàn/quyết toán: {walletRes.Message}", 400);
                    }

                    if (yc.SoTienDuocHoan == 0 &&
                        yc.HoanTien == null &&
                        !await db.HoanTiens.AnyAsync(h => h.MaYeuCauHuy == yc.MaYeuCauHuy, ct))
                    {
                        db.HoanTiens.Add(new HoanTien
                        {
                            MaYeuCauHuy = yc.MaYeuCauHuy,
                            MaGiaoDichVi = null,
                            SoTienHoan = 0,
                            NgayHoanTien = DateTime.UtcNow,
                            TrangThai = true
                        });
                    }

                    yc.TrangThai = TrangThaiYeuCauHuy.DaDuyet;
                    yc.DaDuyet = true;
                    yc.NguoiDuyet = adminUserId;

                    booking.TrangThai = TrangThaiDatLich.DaHuy;
                    booking.NguoiHuy = yc.MaNguoiDungHuy;

                    // Phương án A (chuẩn UML DatLich.MaLichRanh [UQ]): Đánh dấu LichRanh = DaHuy
                    if (slot != null)
                    {
                        slot.TrangThai = TrangThaiLichRanh.DaHuy;
                        if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
                    }

                    if (booking.PhienHoc1V1 != null)
                        booking.PhienHoc1V1.TrangThai = TrangThaiPhienHoc.VangMat;

                    await db.SaveChangesAsync(ct);
                    if (tx != null) await tx.CommitAsync(ct);

                    if (studentUserId > 0)
                    {
                        notifyStudentUserId = studentUserId;
                        if (yc.SoTienDuocHoan > 0 && yc.SoTienDuocHoan >= booking.GiaTien)
                        {
                            notifyStudentMsg = $"Admin đã duyệt yêu cầu hủy buổi học #{booking.MaDatLich}. Số tiền {yc.SoTienDuocHoan:N0}đ (100% học phí) đã được hoàn vào ví của bạn.";
                        }
                        else if (yc.SoTienDuocHoan > 0)
                        {
                            var refundPct = booking.GiaTien > 0
                                ? Math.Round((double)(yc.SoTienDuocHoan / booking.GiaTien) * 100, 1)
                                : 0;
                            notifyStudentMsg = $"Admin đã duyệt yêu cầu hủy buổi học #{booking.MaDatLich}. Số tiền {yc.SoTienDuocHoan:N0}đ ({refundPct}% học phí theo chính sách) đã được hoàn vào ví của bạn.";
                        }
                        else if (yc.DungHan)
                        {
                            notifyStudentMsg = $"Admin đã duyệt hủy buổi học #{booking.MaDatLich} theo chính sách hủy hiện hành (tỷ lệ hoàn 0%, số tiền hoàn 0đ).";
                        }
                        else
                        {
                            notifyStudentMsg = $"Admin đã duyệt hủy muộn buổi học #{booking.MaDatLich} (hủy muộn sau mốc báo trước {policyHours} giờ, số tiền hoàn 0đ theo chính sách).";
                        }
                    }
                    if (teacherUserId > 0)
                    {
                        notifyTeacherUserId = teacherUserId;
                        if (yc.SoTienDuocHoan > 0 && yc.SoTienDuocHoan >= booking.GiaTien)
                        {
                            notifyTeacherMsg = $"Buổi dạy #{booking.MaDatLich} đã được duyệt hủy và hoàn 100% học phí cho học sinh.";
                        }
                        else if (yc.SoTienDuocHoan > 0)
                        {
                            var remainingAmount = booking.GiaTien - yc.SoTienDuocHoan;
                            notifyTeacherMsg = $"Buổi dạy #{booking.MaDatLich} đã được duyệt hủy (hoàn {yc.SoTienDuocHoan:N0}đ cho học sinh). Phần còn lại ({remainingAmount:N0} đ trước phí nền tảng) đã được quyết toán vào ví của bạn theo chính sách hoa hồng hiện hành.";
                        }
                        else if (yc.DungHan)
                        {
                            notifyTeacherMsg = $"Buổi dạy #{booking.MaDatLich} đã được duyệt hủy theo chính sách hủy hiện hành (tỷ lệ hoàn 0%). Phần học phí đã được quyết toán theo chính sách hoa hồng.";
                        }
                        else
                        {
                            notifyTeacherMsg = $"Buổi dạy #{booking.MaDatLich} bị hủy muộn sau mốc báo trước {policyHours} giờ. {walletRes.Message}";
                        }
                    }

                    await db.Entry(yc).Reference(x => x.HoanTien).LoadAsync(ct);
                    resultDto = MapCancellation(yc, await GetRequesterNameAsync(yc, ct), fallbackPolicy);
                    resultMsg = $"Đã duyệt hủy buổi học. {walletRes.Message}";
                }
                else
                {
                    var now = DateTime.UtcNow;
                    yc.TrangThai = TrangThaiYeuCauHuy.TuChoi;
                    yc.DaDuyet = false;
                    yc.NguoiDuyet = adminUserId;

                    // Nếu giáo viên gửi hủy khi buổi học đang diễn ra và Admin từ chối, gắn mốc GV_ROI (theo định dạng TutoringService.ParseSystemState đọc) để GV phải quay lại phòng dạy
                    var session = booking.PhienHoc1V1;
                    var slotStartUtc = AsUtc(slot?.ThoiGianBatDau ?? booking.ThoiGianDat);
                    var endUtc = AsUtc(slot?.ThoiGianKetThuc ?? slotStartUtc.AddMinutes(90));
                    if (booking.TrangThai == TrangThaiDatLich.DangDienRa &&
                        teacherUserId > 0 &&
                        yc.MaNguoiDungHuy == teacherUserId &&
                        session != null &&
                        !session.DaHoanThanhNghiemThu &&
                        session.GioVaoGiaoVien.HasValue &&
                        now < endUtc)
                    {
                        if (string.IsNullOrWhiteSpace(session.GhiChuBuoiHoc) ||
                            !session.GhiChuBuoiHoc.Contains("[SYS:GV_ROI=", StringComparison.Ordinal))
                        {
                            var gvLeaveTag = $"[SYS:GV_ROI={now:yyyyMMdd'T'HHmmss'Z'}]";
                            if (string.IsNullOrWhiteSpace(session.GhiChuBuoiHoc))
                            {
                                session.GhiChuBuoiHoc = gvLeaveTag;
                            }
                            else
                            {
                                var existingNote = session.GhiChuBuoiHoc.Trim();
                                const int maxLen = 500;
                                var maxPrefixLen = maxLen - 1 - gvLeaveTag.Length;
                                if (existingNote.Length > maxPrefixLen)
                                    existingNote = existingNote[..Math.Max(0, maxPrefixLen)].TrimEnd();
                                session.GhiChuBuoiHoc = string.IsNullOrEmpty(existingNote)
                                    ? gvLeaveTag
                                    : $"{existingNote} {gvLeaveTag}";
                            }
                        }
                    }

                    await db.SaveChangesAsync(ct);
                    if (tx != null) await tx.CommitAsync(ct);

                    notifyRejectUserId = yc.MaNguoiDungHuy;
                    var defaultRejectStatus = booking.TrangThai switch
                    {
                        TrangThaiDatLich.HoanThanh => "Buổi học đã hoàn thành trước đó.",
                        TrangThaiDatLich.DaHuy => "Buổi học đã được đóng trước đó.",
                        _ => "Buổi học vẫn diễn ra bình thường."
                    };
                    notifyRejectMsg = $"Yêu cầu hủy buổi học #{booking.MaDatLich} không được Admin chấp thuận. {(string.IsNullOrWhiteSpace(request.GhiChu) ? defaultRejectStatus : $"Lý do: {request.GhiChu}")}";

                    resultDto = MapCancellation(yc, await GetRequesterNameAsync(yc, ct), fallbackPolicy);
                    resultMsg = "Đã từ chối yêu cầu hủy buổi học.";
                }
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync(ct);
                logger.LogError(ex, "Lỗi duyệt yêu cầu hủy #{CancelId}", maYeuCauHuy);
                return Tv4ServiceResult<CancellationDto>.Fail("Không thể xử lý yêu cầu hủy lúc này.", 500);
            }
        }
        finally
        {
            bookingLock.Release();
        }

        if (notifyStudentUserId > 0 && !string.IsNullOrEmpty(notifyStudentMsg))
            await SafeNotifyAsync(notifyStudentUserId, "Yêu cầu hủy buổi học đã được duyệt", notifyStudentMsg);

        if (notifyTeacherUserId > 0 && !string.IsNullOrEmpty(notifyTeacherMsg))
            await SafeNotifyAsync(notifyTeacherUserId, "Cập nhật trạng thái hủy buổi dạy 1-1", notifyTeacherMsg);

        if (notifyRejectUserId > 0 && !string.IsNullOrEmpty(notifyRejectMsg))
            await SafeNotifyAsync(notifyRejectUserId, "Yêu cầu hủy buổi học bị từ chối", notifyRejectMsg);

        return Tv4ServiceResult<CancellationDto>.Ok(resultDto, resultMsg);
    }
}
