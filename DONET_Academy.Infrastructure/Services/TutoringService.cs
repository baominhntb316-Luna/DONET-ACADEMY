using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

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
    private static byte[] NextRowVersion() => Guid.NewGuid().ToByteArray().Take(8).ToArray();

    private static DateTime NormalizeToUtc(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt.AddHours(-7), DateTimeKind.Utc) // Giờ Việt Nam (UTC+7)
    };

    private static string? EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : null;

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

    private static SlotDto MapSlot(LichRanhGiaoVien slot, string? studentName = null) => new(
        slot.MaLichRanh,
        slot.MaHoSoGiaoVien,
        slot.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên DONET",
        slot.MaMonHoc,
        slot.MonHoc?.TenMonHoc ?? "Môn học",
        slot.ThoiGianBatDau,
        slot.ThoiGianKetThuc,
        slot.GiaTien,
        slot.TrangThai.ToString(),
        EncodeRowVersion(slot.RowVersion),
        studentName);

    private static BookingDto MapBooking(DatLich d)
    {
        var slot = d.LichRanhGiaoVien;
        var policy = d.ChinhSachHuy;
        return new BookingDto(
            d.MaDatLich,
            d.MaLichRanh,
            d.MaHoSoHocSinh,
            d.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            slot?.MaHoSoGiaoVien ?? 0,
            slot?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên",
            slot?.MonHoc?.TenMonHoc ?? "Môn học",
            slot?.ThoiGianBatDau ?? d.ThoiGianDat,
            slot?.ThoiGianKetThuc ?? d.ThoiGianDat.AddMinutes(90),
            d.GiaTien,
            d.ThoiGianDat,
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
            policy?.TiLeHoanTien ?? 1.0);
    }

    private static SessionDto MapSession(PhienHoc1V1 p)
    {
        var d = p.DatLich!;
        var slot = d.LichRanhGiaoVien;
        return new SessionDto(
            p.MaPhienHoc,
            p.MaDatLich,
            p.MaPhong,
            p.LinkPhongHoc,
            slot?.MonHoc?.TenMonHoc ?? "Môn học",
            d.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
            slot?.HoSoGiaoVien?.NguoiDung?.HoTen ?? "Giáo viên",
            slot?.ThoiGianBatDau ?? d.ThoiGianDat,
            slot?.ThoiGianKetThuc ?? d.ThoiGianDat.AddMinutes(90),
            d.GiaTien,
            p.GioVaoHocSinh,
            p.GioVaoGiaoVien,
            p.ThoiGianVaoThucTe,
            p.KetThucThucTe,
            p.TrangThai.ToString(),
            p.DaHoanThanhNghiemThu,
            p.GhiChuBuoiHoc);
    }

    public async Task<List<TutorListItemDto>> GetApprovedTutorsAsync(int? maMonHoc = null, string? search = null, decimal? maxPrice = null, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var teachers = await db.HoSoGiaoViens
            .AsNoTracking()
            .Include(g => g.NguoiDung).ThenInclude(n => n!.TaiKhoan)
            .Include(g => g.LichRanhGiaoViens).ThenInclude(l => l.MonHoc)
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
            .Where(gm => teacherIds.Contains(gm.MaHoSoGiaoVien) && gm.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet)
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
                .Where(s => s.TrangThai == TrangThaiLichRanh.Trong && s.ThoiGianBatDau > now)
                .Where(s => !maMonHoc.HasValue || s.MaMonHoc == maMonHoc.Value)
                .Where(s => !maxPrice.HasValue || s.GiaTien <= maxPrice.Value)
                .OrderBy(s => s.ThoiGianBatDau)
                .Select(s => new SlotDto(
                    s.MaLichRanh,
                    s.MaHoSoGiaoVien,
                    name,
                    s.MaMonHoc,
                    s.MonHoc?.TenMonHoc ?? "Môn học",
                    s.ThoiGianBatDau,
                    s.ThoiGianKetThuc,
                    s.GiaTien,
                    s.TrangThai.ToString(),
                    EncodeRowVersion(s.RowVersion)))
                .ToList();

            if (maxPrice.HasValue && availableSlots.Count == 0 && !approvedSubjects.Any(m => m.GiaTienMoiGio <= maxPrice.Value))
                continue;

            results.Add(new TutorListItemDto(
                g.MaHoSoGiaoVien,
                name,
                g.GioiThieu,
                g.BangCapChungChi,
                g.SoNamKinhNghiem,
                Math.Round(g.DanhGiaTB, 2),
                reviewCounts.GetValueOrDefault(g.MaHoSoGiaoVien, 0),
                approvedSubjects.Select(m => new TutorSubjectRateDto(m.MaMonHoc, subjectMap.GetValueOrDefault(m.MaMonHoc, "Môn học"), m.GiaTienMoiGio, m.TrinhDo)).ToList(),
                availableSlots));
        }

        return results;
    }

    public async Task<TeacherSchedulePageDto> GetTeacherScheduleAsync(int maHoSoGiaoVien, CancellationToken ct = default)
    {
        var slots = await db.LichRanhGiaoViens
            .AsNoTracking()
            .Include(x => x.MonHoc)
            .Include(x => x.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(x => x.DatLichs).ThenInclude(d => d.HoSoHocSinh).ThenInclude(hs => hs!.NguoiDung)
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
            .Where(m => approvedSubjectIds.Contains(m.MaMonHoc))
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
        if (!await eligibilityService.CanTeachAsync(maHoSoGiaoVien, request.MaMonHoc, ct))
            return Tv4ServiceResult<SlotDto>.Fail("Hồ sơ giáo viên hoặc môn học này chưa được Admin duyệt giảng dạy.", 403);

        var start = NormalizeToUtc(request.ThoiGianBatDau);
        var end = NormalizeToUtc(request.ThoiGianKetThuc);

        if (start <= DateTime.UtcNow.AddMinutes(10))
            return Tv4ServiceResult<SlotDto>.Fail("Thời gian bắt đầu ca dạy phải ở tương lai (ít nhất sau hiện tại 10 phút).", 400);
        if (end <= start.AddMinutes(29))
            return Tv4ServiceResult<SlotDto>.Fail("Thời lượng một buổi học 1-1 tối thiểu phải từ 30 phút trở lên.", 400);

        var hasOverlap = await db.LichRanhGiaoViens.AnyAsync(x =>
            x.MaHoSoGiaoVien == maHoSoGiaoVien &&
            x.TrangThai != TrangThaiLichRanh.DaHuy &&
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

    public async Task<Tv4ServiceResult<SlotDto>> UpdateSlotAsync(int maHoSoGiaoVien, int maLichRanh, UpdateSlotRequest request, CancellationToken ct = default)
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

        if (!string.IsNullOrWhiteSpace(request.RowVersionBase64))
        {
            byte[] providedVersion;
            try { providedVersion = Convert.FromBase64String(request.RowVersionBase64); }
            catch { return Tv4ServiceResult<SlotDto>.Fail("Mã phiên bản dữ liệu (RowVersion) không hợp lệ.", 400); }

            if (slot.RowVersion is { Length: > 0 } && !slot.RowVersion.SequenceEqual(providedVersion))
                return Tv4ServiceResult<SlotDto>.Fail("Khung giờ đã thay đổi bởi thao tác khác. Vui lòng tải lại.", 409);

            if (db.Database.IsRelational())
                db.Entry(slot).Property(x => x.RowVersion).OriginalValue = providedVersion;
        }

        var start = NormalizeToUtc(request.ThoiGianBatDau);
        var end = NormalizeToUtc(request.ThoiGianKetThuc);
        if (start <= DateTime.UtcNow.AddMinutes(10) || end <= start.AddMinutes(29))
            return Tv4ServiceResult<SlotDto>.Fail("Thời gian buổi học không hợp lệ (tối thiểu 30 phút và ở tương lai).", 400);

        var hasOverlap = await db.LichRanhGiaoViens.AnyAsync(x =>
            x.MaHoSoGiaoVien == maHoSoGiaoVien &&
            x.MaLichRanh != maLichRanh &&
            x.TrangThai != TrangThaiLichRanh.DaHuy &&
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

    public async Task<Tv4ServiceResult<bool>> DeleteSlotAsync(int maHoSoGiaoVien, int maLichRanh, CancellationToken ct = default)
    {
        var slot = await db.LichRanhGiaoViens.FirstOrDefaultAsync(x => x.MaLichRanh == maLichRanh, ct);
        if (slot == null) return Tv4ServiceResult<bool>.Fail("Không tìm thấy khung giờ.", 404);
        if (slot.MaHoSoGiaoVien != maHoSoGiaoVien)
            return Tv4ServiceResult<bool>.Fail("Bạn không có quyền xóa khung giờ này.", 403);
        if (slot.TrangThai != TrangThaiLichRanh.Trong || await db.DatLichs.AnyAsync(d => d.MaLichRanh == maLichRanh, ct))
            return Tv4ServiceResult<bool>.Fail("Không thể xóa khung giờ đã có học sinh đặt.", 409);

        db.LichRanhGiaoViens.Remove(slot);
        await db.SaveChangesAsync(ct);
        return Tv4ServiceResult<bool>.Ok(true, "Đã xóa khung giờ rảnh.");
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

        var policy = await db.ChinhSachHuys
            .AsNoTracking()
            .Where(x => x.TrangThai)
            .OrderByDescending(x => x.HieuLucTu)
            .FirstOrDefaultAsync(ct);

        var policyDto = policy != null
            ? new CancelPolicyDto(policy.MaChinhSachHuy, policy.TenChinhSach, policy.SoGioTruocBuoiHoc, policy.TiLeHoanTien, policy.MoTa, policy.HieuLucTu, policy.TrangThai)
            : new CancelPolicyDto(0, "Hủy trước 48 giờ hoàn 100%", 48, 1.0, "Hoàn 100% học phí khi hủy trước buổi học tối thiểu 48 giờ.", DateTime.UtcNow, true);

        return Tv4ServiceResult<BookingConfirmDto>.Ok(new BookingConfirmDto(MapSlot(slot), policyDto));
    }

    public async Task<Tv4ServiceResult<BookingDto>> BookSlotAsync(int maHoSoHocSinh, CreateBookingRequest request, CancellationToken ct = default)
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

        if (slot.TrangThai != TrangThaiLichRanh.Trong || await db.DatLichs.AnyAsync(d => d.MaLichRanh == slot.MaLichRanh, ct))
            return Tv4ServiceResult<BookingDto>.Fail("Rất tiếc, khung giờ này đã được học sinh khác đặt trước.", 409);

        if (slot.ThoiGianBatDau <= DateTime.UtcNow)
            return Tv4ServiceResult<BookingDto>.Fail("Không thể đặt khung giờ đã qua thời điểm bắt đầu.", 400);

        if (!await eligibilityService.CanTeachAsync(slot.MaHoSoGiaoVien, slot.MaMonHoc, ct))
            return Tv4ServiceResult<BookingDto>.Fail("Giáo viên hiện không đủ điều kiện nhận lớp môn này.", 400);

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

        try
        {
            // Khóa slot bằng Optimistic Concurrency (RowVersion)
            slot.TrangThai = TrangThaiLichRanh.DaDat;
            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();

            var datLich = new DatLich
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

            // Gọi IWalletService tạm giữ Escrow (dùng chung transaction hiện tại nếu có)
            var escrowResult = await walletService.TamGiuTienDatLichAsync(maHoSoHocSinh, datLich.MaDatLich, slot.GiaTien, ct);
            if (!escrowResult.Success)
            {
                if (tx != null)
                {
                    await tx.RollbackAsync(ct);
                }
                else
                {
                    // Fallback rollback thủ công cho InMemoryDemo
                    db.DatLichs.Remove(datLich);
                    slot.TrangThai = TrangThaiLichRanh.Trong;
                    slot.RowVersion = NextRowVersion();
                    await db.SaveChangesAsync(ct);
                }
                return Tv4ServiceResult<BookingDto>.Fail(escrowResult.Message, 400);
            }

            var roomCode = $"DONET-{datLich.MaDatLich}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var session = new PhienHoc1V1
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
            await SafeNotifyAsync(student.MaNguoiDung,
                "Đặt lịch gia sư 1-1 thành công",
                $"Bạn đã đặt buổi học {subjectName} với {slot.HoSoGiaoVien?.NguoiDung?.HoTen} lúc {vnStart:dd/MM HH:mm} (giờ VN). Học phí {slot.GiaTien:N0}đ đang được tạm giữ an toàn.");
            if (teacherUserId > 0)
            {
                await SafeNotifyAsync(teacherUserId,
                    "Có học sinh mới đặt lịch 1-1",
                    $"Học sinh {student.NguoiDung?.HoTen} vừa đặt ca dạy {subjectName} lúc {vnStart:dd/MM HH:mm} (giờ VN, Mã phòng: {roomCode}).");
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

            return Tv4ServiceResult<BookingDto>.Ok(MapBooking(loaded), "Đặt lịch học 1-1 và ký quỹ học phí thành công!", 201);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            return Tv4ServiceResult<BookingDto>.Fail("Khung giờ này vừa được học sinh khác đặt trước trong tích tắc. Vui lòng chọn ca khác.", 409);
        }
        catch (DbUpdateException ex)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            logger.LogWarning(ex, "Xung đột Unique Index khi đặt lịch MaLichRanh={SlotId}", request.MaLichRanh);
            return Tv4ServiceResult<BookingDto>.Fail("Khung giờ này đã có lượt đặt lịch trước đó.", 409);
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
            .Where(p => p.DatLich != null && p.DatLich.TrangThai != TrangThaiDatLich.DaHuy);

        if (role == Tv1Roles.Student)
            query = query.Where(p => p.DatLich!.HoSoHocSinh!.MaNguoiDung == maNguoiDung);
        else if (role == Tv1Roles.Teacher)
            query = query.Where(p => p.DatLich!.LichRanhGiaoVien!.HoSoGiaoVien!.MaNguoiDung == maNguoiDung);

        var items = await query.OrderByDescending(p => p.DatLich!.LichRanhGiaoVien!.ThoiGianBatDau).ToListAsync(ct);
        return items.Select(MapSession).ToList();
    }

    public async Task<Tv4ServiceResult<SessionDto>> GetSessionByIdAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default)
    {
        var session = await db.PhienHoc1V1s
            .AsNoTracking()
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == maPhienHoc, ct);

        if (session?.DatLich == null)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);
        if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học này đã bị hủy, phòng học không còn hiệu lực.", 400);

        var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
        var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
        if (!isStudent && !isTeacher && role != Tv1Roles.Admin)
            return Tv4ServiceResult<SessionDto>.Fail("Bạn không thuộc phiên học 1-1 này.", 403);

        return Tv4ServiceResult<SessionDto>.Ok(MapSession(session));
    }

    public async Task<Tv4ServiceResult<SessionDto>> JoinSessionAsync(int maNguoiDung, string role, int maPhienHoc, CancellationToken ct = default)
    {
        var session = await db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == maPhienHoc, ct);

        if (session?.DatLich == null)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);
        if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học này đã bị hủy, không thể vào phòng.", 400);

        var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
        var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
        if (!isStudent && !isTeacher && role != Tv1Roles.Admin)
            return Tv4ServiceResult<SessionDto>.Fail("Bạn không thuộc phiên học 1-1 này.", 403);

        var now = DateTime.UtcNow;
        if (isStudent && session.GioVaoHocSinh == null) session.GioVaoHocSinh = now;
        if (isTeacher && session.GioVaoGiaoVien == null) session.GioVaoGiaoVien = now;
        session.ThoiGianVaoThucTe ??= now;

        if (!session.DaHoanThanhNghiemThu)
        {
            session.TrangThai = TrangThaiPhienHoc.DangDienRa;
            session.DatLich.TrangThai = TrangThaiDatLich.DangDienRa;
            if (session.DatLich.LichRanhGiaoVien != null)
            {
                session.DatLich.LichRanhGiaoVien.TrangThai = TrangThaiLichRanh.DangHoc;
                if (!db.Database.IsRelational()) session.DatLich.LichRanhGiaoVien.RowVersion = NextRowVersion();
            }
        }

        await db.SaveChangesAsync(ct);
        return Tv4ServiceResult<SessionDto>.Ok(MapSession(session), "Đã ghi nhận giờ vào phòng học trực tuyến.");
    }

    public async Task<Tv4ServiceResult<SessionDto>> CompleteSessionAsync(int maNguoiDung, string role, int maPhienHoc, CompleteSessionRequest request, CancellationToken ct = default)
    {
        var session = await db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien).ThenInclude(g => g!.NguoiDung)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .FirstOrDefaultAsync(p => p.MaPhienHoc == maPhienHoc, ct);

        if (session?.DatLich == null)
            return Tv4ServiceResult<SessionDto>.Fail("Không tìm thấy phiên học 1-1.", 404);

        var isTeacher = session.DatLich.LichRanhGiaoVien?.HoSoGiaoVien?.MaNguoiDung == maNguoiDung;
        var isStudent = session.DatLich.HoSoHocSinh?.MaNguoiDung == maNguoiDung;
        if (!isTeacher && !isStudent && role != Tv1Roles.Admin)
            return Tv4ServiceResult<SessionDto>.Fail("Bạn không có quyền nghiệm thu buổi học này.", 403);

        if (session.DatLich.TrangThai == TrangThaiDatLich.DaHuy)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học đã bị hủy, không thể nghiệm thu.", 400);

        if (session.DatLich.YeuCauHuyBuoi != null && session.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.ChoDuyet)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học đang có yêu cầu hủy chờ Admin xét duyệt.", 409);

        if (session.DaHoanThanhNghiemThu)
            return Tv4ServiceResult<SessionDto>.Fail("Buổi học này đã được nghiệm thu và quyết toán trước đó.", 409);

        if (isTeacher && !isStudent && role != Tv1Roles.Admin &&
            session.DatLich.LichRanhGiaoVien != null &&
            DateTime.UtcNow < session.DatLich.LichRanhGiaoVien.ThoiGianBatDau)
        {
            return Tv4ServiceResult<SessionDto>.Fail("Chưa đến thời gian bắt đầu buổi học, giáo viên chưa thể tự nghiệm thu.", 400);
        }

        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        try
        {
            // Quyết toán dòng tiền TRƯỚC khi đánh dấu Hoàn thành (đảm bảo an toàn kể cả ở chế độ InMemory không có transaction)
            var settleResult = await walletService.QuyetToanBuoiHocAsync(session.MaDatLich, ct);
            if (!settleResult.Success)
            {
                if (tx != null) await tx.RollbackAsync(ct);
                return Tv4ServiceResult<SessionDto>.Fail($"Lỗi quyết toán học phí: {settleResult.Message}", 400);
            }

            var now = DateTime.UtcNow;
            session.ThoiGianVaoThucTe ??= now;
            session.KetThucThucTe = now;
            session.DaHoanThanhNghiemThu = true;
            session.TrangThai = TrangThaiPhienHoc.DaHoanThanh;
            if (!string.IsNullOrWhiteSpace(request.GhiChuBuoiHoc))
                session.GhiChuBuoiHoc = request.GhiChuBuoiHoc.Trim();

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

            if (studentUserId > 0)
            {
                await SafeNotifyAsync(studentUserId,
                    "Buổi học 1-1 đã hoàn thành",
                    $"Buổi học {subjectName} (#{session.MaDatLich}) đã nghiệm thu thành công. Bạn hãy gửi đánh giá chất lượng cho giáo viên nhé!");
            }
            if (teacherUserId > 0)
            {
                await SafeNotifyAsync(teacherUserId,
                    "Quyết toán thu nhập buổi dạy 1-1",
                    $"Buổi dạy {subjectName} (#{session.MaDatLich}) đã hoàn thành. {settleResult.Message}");
            }

            return Tv4ServiceResult<SessionDto>.Ok(MapSession(session), $"Đã nghiệm thu buổi học. {settleResult.Message}");
        }
        catch (Exception ex)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            logger.LogError(ex, "Lỗi nghiệm thu phiên học #{SessionId}", maPhienHoc);
            return Tv4ServiceResult<SessionDto>.Fail("Không thể hoàn tất nghiệm thu buổi học lúc này.", 500);
        }
    }

    public async Task<int> AutoCompleteOverdueSessionsAsync(CancellationToken ct = default)
    {
        var threshold = DateTime.UtcNow.AddHours(-2);
        var overdueSessions = await db.PhienHoc1V1s
            .Include(p => p.DatLich).ThenInclude(d => d!.LichRanhGiaoVien)
            .Include(p => p.DatLich).ThenInclude(d => d!.YeuCauHuyBuoi)
            .Where(p => !p.DaHoanThanhNghiemThu &&
                        p.DatLich != null &&
                        (p.DatLich.TrangThai == TrangThaiDatLich.DaDat || p.DatLich.TrangThai == TrangThaiDatLich.DangDienRa) &&
                        (p.DatLich.YeuCauHuyBuoi == null || p.DatLich.YeuCauHuyBuoi.TrangThai == TrangThaiYeuCauHuy.TuChoi) &&
                        p.DatLich.LichRanhGiaoVien != null &&
                        p.DatLich.LichRanhGiaoVien.ThoiGianKetThuc <= threshold)
            .Select(p => p.MaPhienHoc)
            .ToListAsync(ct);

        var count = 0;
        foreach (var sessionId in overdueSessions)
        {
            var res = await CompleteSessionAsync(0, Tv1Roles.Admin, sessionId, new CompleteSessionRequest("Tự động nghiệm thu sau 2 giờ kết thúc ca học."), ct);
            if (res.Success) count++;
        }
        return count;
    }

    public async Task<Tv4ServiceResult<ReviewDto>> CreateReviewAsync(int maHoSoHocSinh, CreateReviewRequest request, CancellationToken ct = default)
    {
        var booking = await db.DatLichs
            .Include(d => d.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Include(d => d.LichRanhGiaoVien).ThenInclude(l => l!.HoSoGiaoVien)
            .Include(d => d.DanhGia)
            .FirstOrDefaultAsync(d => d.MaDatLich == request.MaDatLich, ct);

        if (booking == null)
            return Tv4ServiceResult<ReviewDto>.Fail("Không tìm thấy lịch học cần đánh giá.", 404);
        if (booking.MaHoSoHocSinh != maHoSoHocSinh)
            return Tv4ServiceResult<ReviewDto>.Fail("Bạn chỉ có thể đánh giá buổi học của chính mình.", 403);
        if (booking.TrangThai != TrangThaiDatLich.HoanThanh)
            return Tv4ServiceResult<ReviewDto>.Fail("Chỉ được đánh giá sau khi buổi học đã hoàn thành nghiệm thu.", 400);
        if (booking.DanhGia != null)
            return Tv4ServiceResult<ReviewDto>.Fail("Bạn đã đánh giá buổi học này trước đó rồi.", 409);

        var review = new DanhGia
        {
            MaDatLich = booking.MaDatLich,
            SoSao = request.SoSao,
            BinhLuan = request.BinhLuan?.Trim(),
            NgayDanhGia = DateTime.UtcNow
        };
        db.DanhGias.Add(review);
        await db.SaveChangesAsync(ct);

        // Cập nhật lại điểm trung bình DanhGiaTB trên HoSoGiaoVien
        var teacher = booking.LichRanhGiaoVien?.HoSoGiaoVien;
        if (teacher != null)
        {
            var avg = await db.DanhGias
                .Where(r => r.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien)
                .AverageAsync(r => (double)r.SoSao, ct);
            teacher.DanhGiaTB = Math.Round(avg, 2);
            if (!db.Database.IsRelational()) teacher.RowVersion = NextRowVersion();
            await db.SaveChangesAsync(ct);

            await SafeNotifyAsync(teacher.MaNguoiDung,
                $"Bạn nhận được đánh giá {request.SoSao} sao mới",
                $"Học sinh {booking.HoSoHocSinh?.NguoiDung?.HoTen} vừa đánh giá {request.SoSao}/5 sao cho buổi học {booking.LichRanhGiaoVien?.MonHoc?.TenMonHoc}.");
        }

        return Tv4ServiceResult<ReviewDto>.Ok(
            new ReviewDto(
                review.MaDanhGia,
                review.MaDatLich,
                booking.HoSoHocSinh?.NguoiDung?.HoTen ?? "Học sinh",
                booking.LichRanhGiaoVien?.MonHoc?.TenMonHoc ?? "Môn học",
                review.SoSao,
                review.BinhLuan,
                review.NgayDanhGia),
            "Cảm ơn bạn đã gửi đánh giá cho buổi học!",
            201);
    }

    public async Task<List<ReviewDto>> GetTeacherReviewsAsync(int maHoSoGiaoVien, CancellationToken ct = default)
    {
        return await db.DanhGias
            .AsNoTracking()
            .Include(r => r.DatLich).ThenInclude(d => d!.HoSoHocSinh).ThenInclude(h => h!.NguoiDung)
            .Include(r => r.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).ThenInclude(l => l!.MonHoc)
            .Where(r => r.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien == maHoSoGiaoVien)
            .OrderByDescending(r => r.NgayDanhGia)
            .Select(r => new ReviewDto(
                r.MaDanhGia,
                r.MaDatLich,
                r.DatLich!.HoSoHocSinh!.NguoiDung!.HoTen,
                r.DatLich.LichRanhGiaoVien!.MonHoc!.TenMonHoc,
                r.SoSao,
                r.BinhLuan,
                r.NgayDanhGia))
            .ToListAsync(ct);
    }
}
