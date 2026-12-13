using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = Tv1Roles.Admin)]
public sealed class AdminIdentityController(
    ApplicationDbContext db,
    ICurrentUserService current,
    UserManager<ApplicationUser> users,
    INotificationService notifications,
    IWalletService walletService) : ControllerBase
{
    private static DateTime EnsureUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

    private static byte[] NextRowVersion() => Guid.NewGuid().ToByteArray().Take(8).ToArray();

    private async Task<(bool Success, string? ErrorMessage, List<(int StudentUserId, int MaDatLich, decimal GiaTien)> Refunds)>
        CleanupTeacherSlotsAndRefundBookingsAsync(int teacherProfileId, int? specificSubjectId, int adminUserId, string reason, CancellationToken ct)
    {
        var openSlotsQuery = db.LichRanhGiaoViens
            .Where(s => s.MaHoSoGiaoVien == teacherProfileId && s.TrangThai == TrangThaiLichRanh.Trong);
        if (specificSubjectId.HasValue)
            openSlotsQuery = openSlotsQuery.Where(s => s.MaMonHoc == specificSubjectId.Value);

        var openSlots = await openSlotsQuery.ToListAsync(ct);
        foreach (var slot in openSlots)
        {
            slot.TrangThai = TrangThaiLichRanh.DaHuy;
            if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
        }

        var candidateBookingIdsQuery = db.DatLichs
            .AsNoTracking()
            .Where(d => d.LichRanhGiaoVien != null
                        && d.LichRanhGiaoVien.MaHoSoGiaoVien == teacherProfileId
                        && (d.TrangThai == TrangThaiDatLich.DaDat || d.TrangThai == TrangThaiDatLich.DangDienRa)
                        && (d.PhienHoc1V1 == null || !d.PhienHoc1V1.DaHoanThanhNghiemThu)
                        && d.KhoanTamGiu != null
                        && !d.KhoanTamGiu.DaGiaiPhong);

        if (specificSubjectId.HasValue)
            candidateBookingIdsQuery = candidateBookingIdsQuery.Where(d => d.LichRanhGiaoVien!.MaMonHoc == specificSubjectId.Value);

        var bookingIdsToLock = new SortedSet<int>(await candidateBookingIdsQuery.Select(d => d.MaDatLich).ToListAsync(ct));
        var refunds = new List<(int StudentUserId, int MaDatLich, decimal GiaTien)>();
        if (bookingIdsToLock.Count == 0)
            return (true, null, refunds);

        var truncatedReason = reason.Length <= 500 ? reason : reason[..500];
        var now = DateTime.UtcNow;
        var acquiredBookingLocks = new List<SemaphoreSlim>(bookingIdsToLock.Count);

        try
        {
            foreach (var bookingId in bookingIdsToLock)
            {
                var bookingLock = TutoringConcurrencyLocks.GetBookingLock(bookingId);
                await bookingLock.WaitAsync(ct);
                acquiredBookingLocks.Add(bookingLock);
            }

            var activeBookings = await db.DatLichs
                .Include(d => d.LichRanhGiaoVien)
                .Include(d => d.HoSoHocSinh)
                .Include(d => d.PhienHoc1V1)
                .Include(d => d.KhoanTamGiu)
                .Include(d => d.YeuCauHuyBuoi)
                .Where(d => bookingIdsToLock.Contains(d.MaDatLich))
                .ToListAsync(ct);

            foreach (var d in activeBookings)
            {
                if (d.TrangThai != TrangThaiDatLich.DaDat && d.TrangThai != TrangThaiDatLich.DangDienRa)
                    continue;
                if (d.PhienHoc1V1?.DaHoanThanhNghiemThu == true)
                    continue;
                if (d.KhoanTamGiu == null || d.KhoanTamGiu.DaGiaiPhong)
                    continue;

                var slot = d.LichRanhGiaoVien;
                var session = d.PhienHoc1V1;
                // Không tự động thu hồi 100% đối với buổi DangDienRa đã dạy xong qua ThoiGianKetThuc mà cả 2 bên đều đã điểm danh
                if (d.TrangThai == TrangThaiDatLich.DangDienRa &&
                    slot != null &&
                    EnsureUtc(slot.ThoiGianKetThuc) <= now &&
                    session?.GioVaoGiaoVien != null &&
                    session?.GioVaoHocSinh != null)
                {
                    continue;
                }

                var yc = d.YeuCauHuyBuoi;
                if (yc == null)
                {
                    yc = new YeuCauHuyBuoi
                    {
                        MaDatLich = d.MaDatLich,
                        MaNguoiDungHuy = adminUserId,
                        ThoiGianHuy = now,
                        LyDoHuy = truncatedReason,
                        DungHan = true,
                        SoTienDuocHoan = d.GiaTien,
                        TrangThai = TrangThaiYeuCauHuy.DaDuyet,
                        DaDuyet = true,
                        NguoiDuyet = adminUserId
                    };
                    db.YeuCauHuyBuois.Add(yc);
                }
                else
                {
                    yc.TrangThai = TrangThaiYeuCauHuy.DaDuyet;
                    yc.DaDuyet = true;
                    yc.SoTienDuocHoan = d.GiaTien;
                    yc.DungHan = true;
                    yc.NguoiDuyet = adminUserId;
                    if (string.IsNullOrWhiteSpace(yc.LyDoHuy))
                        yc.LyDoHuy = truncatedReason;
                }

                await db.SaveChangesAsync(ct);

                var refundResult = await walletService.HoanTienHuyLichAsync(yc.MaYeuCauHuy, d.MaDatLich, d.GiaTien, ct);
                if (!refundResult.Success)
                    return (false, refundResult.Message, refunds);

                d.TrangThai = TrangThaiDatLich.DaHuy;
                d.NguoiHuy = adminUserId;
                if (slot != null)
                {
                    slot.TrangThai = TrangThaiLichRanh.DaHuy;
                    if (!db.Database.IsRelational()) slot.RowVersion = NextRowVersion();
                }
                if (session != null)
                    session.TrangThai = TrangThaiPhienHoc.VangMat;

                if (d.HoSoHocSinh != null)
                    refunds.Add((d.HoSoHocSinh.MaNguoiDung, d.MaDatLich, d.GiaTien));
            }

            return (true, null, refunds);
        }
        finally
        {
            for (var i = acquiredBookingLocks.Count - 1; i >= 0; i--)
                acquiredBookingLocks[i].Release();
        }
    }

    private async Task SendRefundNotificationsAsync(List<(int StudentUserId, int MaDatLich, decimal GiaTien)> refunds, string reason)
    {
        foreach (var item in refunds)
        {
            await notifications.TaoThongBaoAsync(
                item.StudentUserId,
                "Lịch học 1-1 đã được hủy và hoàn tiền 100%",
                $"Lịch #{item.MaDatLich} đã bị hủy do {reason}. Số tiền {item.GiaTien:N0}đ đã được hoàn về ví.",
                "/Student/Tutors?tab=bookings");
        }
    }
    [HttpGet("users")]
    public async Task<IActionResult> UsersList()
    {
        var accounts = await db.TaiKhoans.AsNoTracking().OrderBy(x => x.MaTaiKhoan)
            .Select(x => new { x.MaTaiKhoan, x.TenDangNhap, x.Email, x.TrangThai, x.LyDoKhoa }).ToListAsync();
        // Dùng khóa ngoại thật, không dựa vào collection navigation chưa được nạp.
        var people = await db.NguoiDungs.AsNoTracking().Select(x => new { x.MaNguoiDung, x.MaTaiKhoan, x.HoTen }).ToListAsync();
        var emailStates = await db.Users.Where(u => u.MaNguoiDung != null).ToDictionaryAsync(u => u.MaNguoiDung!.Value, u => (bool?)u.EmailConfirmed);
        var identityRoles = await (from user in db.Users.AsNoTracking()
                                   join link in db.UserRoles.AsNoTracking() on user.Id equals link.UserId
                                   join role in db.Roles.AsNoTracking() on link.RoleId equals role.Id
                                   select new { user.MaNguoiDung, Role = role.Name }).ToListAsync();
        var domainRoles = await (from link in db.TaiKhoan_VaiTros.AsNoTracking()
                                 join role in db.VaiTros.AsNoTracking() on link.MaVaiTro equals role.MaVaiTro
                                 select new { link.MaTaiKhoan, Role = role.TenVaiTro }).ToListAsync();
        return Ok(accounts.Select(account =>
        {
            var person = people.SingleOrDefault(x => x.MaTaiKhoan == account.MaTaiKhoan);
            var actual = person == null ? Array.Empty<string>() : identityRoles.Where(x => x.MaNguoiDung == person.MaNguoiDung)
                .Select(x => x.Role).OfType<string>().Distinct().ToArray();
            var legacy = domainRoles.Where(x => x.MaTaiKhoan == account.MaTaiKhoan).Select(x => x.Role).Distinct().ToArray();
            var roles = actual.Length > 0 ? actual : legacy;
            var role = roles.Contains(Tv1Roles.Admin) ? Tv1Roles.Admin :
                roles.FirstOrDefault(r => r is Tv1Roles.Student or Tv1Roles.Teacher) ?? roles.FirstOrDefault() ?? "";
            return new AdminUserDto(account.MaTaiKhoan, person?.HoTen ?? account.TenDangNhap, account.Email, role, account.TrangThai, account.LyDoKhoa, roles, person == null ? null : emailStates.GetValueOrDefault(person.MaNguoiDung));
        }).ToList());
    }
    [HttpPut("users/{id:int}/lock")]
    public async Task<IActionResult> Lock(int id, LockAccountRequest request, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans.Include(x => x.NguoiDung).Include(x => x.TaiKhoan_VaiTros).ThenInclude(x => x.VaiTro).SingleOrDefaultAsync(x => x.MaTaiKhoan == id, ct);
        if (account == null) return NotFound();
        if (await (from link in db.TaiKhoan_VaiTros
                   join role in db.VaiTros on link.MaVaiTro equals role.MaVaiTro
                   where link.MaTaiKhoan == id && role.TenVaiTro == Tv1Roles.Admin
                   select link).AnyAsync(ct)) return Conflict("Không khóa tài khoản quản trị tại đây.");
        if (request.Locked && string.IsNullOrWhiteSpace(request.Reason)) return BadRequest("Cần lý do khóa.");
        var person = await db.NguoiDungs.SingleOrDefaultAsync(x => x.MaTaiKhoan == id, ct);
        var user = person == null ? null : await db.Users.SingleOrDefaultAsync(x => x.MaNguoiDung == person.MaNguoiDung, ct);
        if (user != null && await users.IsInRoleAsync(user, Tv1Roles.Admin)) return Conflict("Không khóa tài khoản quản trị tại đây.");

        var teacherProfile = request.Locked && person != null
            ? await db.HoSoGiaoViens.SingleOrDefaultAsync(x => x.MaNguoiDung == person.MaNguoiDung, ct)
            : null;
        var refunds = new List<(int StudentUserId, int MaDatLich, decimal GiaTien)>();
        var cleanupReason = $"giáo viên bị khóa tài khoản: {request.Reason}";

        await using var tx = request.Locked && teacherProfile != null && db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        account.TrangThai = !request.Locked; account.LyDoKhoa = request.Locked ? request.Reason : null;
        if (user != null)
        {
            var result = await users.UpdateSecurityStampAsync(user);
            if (!result.Succeeded)
            {
                if (tx != null) await tx.RollbackAsync(ct);
                return Conflict("Không thể cập nhật tài khoản.");
            }
        }

        if (request.Locked && teacherProfile != null)
        {
            var cleanup = await CleanupTeacherSlotsAndRefundBookingsAsync(
                teacherProfile.MaHoSoGiaoVien, null, current.GetCurrentUserId(), cleanupReason, ct);
            if (!cleanup.Success)
            {
                if (tx != null) await tx.RollbackAsync(ct);
                return Conflict(cleanup.ErrorMessage ?? "Không thể hoàn tiền cho các lịch đặt của giáo viên.");
            }
            refunds = cleanup.Refunds;
        }

        await db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        await SendRefundNotificationsAsync(refunds, cleanupReason);
        return NoContent();
    }
    private IQueryable<HoSoGiaoVien> TeachersWithRole() => db.HoSoGiaoViens.Where(teacher =>
        db.TaiKhoan_VaiTros.Any(link => link.MaTaiKhoan == teacher.NguoiDung!.MaTaiKhoan && link.VaiTro!.TenVaiTro == Tv1Roles.Teacher));

    [HttpGet("teachers")]
    public async Task<IActionResult> Teachers() => Ok(await TeachersWithRole().Include(x => x.GiaoVien_MonHocs).ThenInclude(x => x.MonHoc)
        .Select(x => new TeacherReviewDto(x.MaHoSoGiaoVien, x.NguoiDung!.HoTen, x.BangCapChungChi, x.UrlHoSo,
            x.TrangThaiDuyet.ToString(), x.LyDoTuChoi, x.NgayDuocThiLai, x.GiaoVien_MonHocs.Select(m => m.MonHoc!.TenMonHoc).ToArray(), x.GiaoVien_MonHocs.Select(m=>new SubjectReviewDto(m.MaMonHoc,m.MonHoc!.TenMonHoc,m.TrangThaiDuyet.ToString(),m.TrinhDo)).ToArray(),x.RowVersion)).ToListAsync());
    [HttpPut("teachers/{id:int}/review")]
    public async Task<IActionResult> Review(int id, ReviewTeacherRequest request, CancellationToken ct = default)
    {
        var teacher = await TeachersWithRole().SingleOrDefaultAsync(x => x.MaHoSoGiaoVien == id, ct);
        if (teacher == null) return NotFound();
        var version = teacher.RowVersion == null ? "initial" : Convert.ToBase64String(teacher.RowVersion);
        if (request.Version != version) return Conflict("Tải lại hồ sơ để duyệt phiên bản hiện tại.");
        var expected = request.Revoke ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.ChoDuyet;
        if (teacher.TrangThaiDuyet != expected || (request.Revoke && request.Approve)) return Conflict("Trạng thái hồ sơ đã thay đổi.");
        if (!request.Approve && (string.IsNullOrWhiteSpace(request.Reason) || request.RetryAfter == null || request.RetryAfter <= DateTime.UtcNow)) return BadRequest("Cần lý do và thời điểm được nộp lại.");

        if (request.Approve && string.IsNullOrWhiteSpace(teacher.BangCapChungChi))
            return BadRequest("Giáo viên chưa nộp thông tin chuyên môn.");
        var adminUserId = current.GetCurrentUserId();
        var refunds = new List<(int StudentUserId, int MaDatLich, decimal GiaTien)>();
        var cleanupReason = request.Revoke ? $"thu hồi quyền dạy: {request.Reason}" : $"hồ sơ giáo viên bị từ chối: {request.Reason}";

        await using var tx = !request.Approve && db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        teacher.TrangThaiDuyet = request.Approve ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.TuChoi;
        teacher.NguoiDuyet = adminUserId;
        teacher.LyDoTuChoi = request.Approve ? null : request.Reason; teacher.NgayDuocThiLai = request.Approve ? null : request.RetryAfter;
        if (!db.Database.IsRelational()) teacher.RowVersion = Guid.NewGuid().ToByteArray();

        try
        {
            // Claim the reviewed version before changing bookings or issuing refunds.
            if (tx != null) await db.SaveChangesAsync(ct);
            if (!request.Approve)
            {
                var cleanup = await CleanupTeacherSlotsAndRefundBookingsAsync(id, null, adminUserId, cleanupReason, ct);
                if (!cleanup.Success) return Conflict(cleanup.ErrorMessage ?? "Không thể hoàn tiền cho các lịch đặt của giáo viên.");
                refunds = cleanup.Refunds;
            }
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            return Conflict("Hồ sơ vừa được xử lý.");
        }
        if (tx != null) await tx.CommitAsync(ct);

        await notifications.TaoThongBaoAsync(
            teacher.MaNguoiDung,
            "Kết quả duyệt hồ sơ",
            request.Approve ? "Hồ sơ đã được duyệt." : request.Revoke ? $"Đã thu hồi quyền dạy: {request.Reason}" : $"Hồ sơ bị từ chối: {request.Reason}",
            request.Approve ? "/Teacher/Schedule" : "/Account/Profile");
        await SendRefundNotificationsAsync(refunds, cleanupReason);
        return NoContent();
    }
    [HttpPut("teachers/{id:int}/subjects/{subjectId:int}/review")]
    public async Task<IActionResult> ReviewSubject(int id, int subjectId, ReviewTeacherRequest request, CancellationToken ct = default)
    {
        var teacher = await db.HoSoGiaoViens.FindAsync([id], ct);
        var subject = await db.GiaoVien_MonHocs.FindAsync([id, subjectId], ct);
        if (teacher == null || subject == null) return NotFound();
        if (teacher.TrangThaiDuyet != TrangThaiHoSoGiaoVien.DaDuyet) return Conflict("Hồ sơ giáo viên chưa được duyệt.");
        var expected = request.Revoke ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.ChoDuyet;
        if (subject.TrangThaiDuyet != expected || (request.Revoke && request.Approve)) return Conflict("Trạng thái môn dạy đã thay đổi.");
        if (request.Revoke && string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { message = "Cần lý do thu hồi môn dạy." });

        var refunds = new List<(int StudentUserId, int MaDatLich, decimal GiaTien)>();
        var rawReason = string.IsNullOrWhiteSpace(request.Reason) ? "môn dạy bị từ chối/thu hồi" : request.Reason.Trim();
        var cleanupReason = request.Revoke ? $"thu hồi môn dạy: {rawReason}" : $"môn dạy chưa được duyệt: {rawReason}";

        await using var tx = !request.Approve && db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        subject.TrangThaiDuyet = request.Approve ? TrangThaiHoSoGiaoVien.DaDuyet : TrangThaiHoSoGiaoVien.TuChoi;

        if (!request.Approve)
        {
            var cleanup = await CleanupTeacherSlotsAndRefundBookingsAsync(id, subjectId, current.GetCurrentUserId(), cleanupReason, ct);
            if (!cleanup.Success)
            {
                if (tx != null) await tx.RollbackAsync(ct);
                return Conflict(cleanup.ErrorMessage ?? "Không thể hoàn tiền cho các lịch đặt của môn dạy.");
            }
            refunds = cleanup.Refunds;
        }

        await db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        await notifications.TaoThongBaoAsync(
            teacher.MaNguoiDung,
            "Kết quả duyệt môn dạy",
            request.Approve ? "Môn dạy đã được duyệt." : request.Revoke ? $"Đã thu hồi môn dạy: {request.Reason}" : "Môn dạy chưa được duyệt.",
            request.Approve ? "/Teacher/Schedule" : "/Account/Profile");
        await SendRefundNotificationsAsync(refunds, cleanupReason);
        return NoContent();
    }
    [HttpGet("settings")]
    public async Task<IActionResult> Settings() => Ok(await db.CauHinhHeThongs.Where(x => x.Khoa != PracticeLibrarySeeder.SeedKey).Select(x => new SettingDto(x.Khoa, x.GiaTri, x.MoTa)).ToListAsync());
    [HttpPut("settings")]
    public async Task<IActionResult> SaveSetting(SettingDto request)
    {
        // Chỉ lưu cấu hình nghiệp vụ công khai; không lưu khóa API/mật khẩu ở đây.
        var key = request.Khoa?.Trim();
        if (string.IsNullOrEmpty(key) || key.Length > 100 || !System.Text.RegularExpressions.Regex.IsMatch(key, @"^[\p{L}\p{N}_.-]+$") || string.IsNullOrWhiteSpace(request.GiaTri) || request.GiaTri.Length > 2000 || request.MoTa?.Length > 250) return BadRequest("Cấu hình không hợp lệ.");
        if (string.Equals(key, "SupportEmail", StringComparison.OrdinalIgnoreCase) && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(request.GiaTri.Trim())) return BadRequest(new { message = "Email hỗ trợ không hợp lệ." });
        var row = await db.CauHinhHeThongs.SingleOrDefaultAsync(x => x.Khoa == key);
        if (row == null) { row = new CauHinhHeThong { Khoa = key }; db.CauHinhHeThongs.Add(row); }
        row.GiaTri = request.GiaTri; row.MoTa = request.MoTa;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) when (db.Entry(row).State == EntityState.Added)
        { return Conflict("Khóa đã được tạo hoặc không thể lưu. Tải lại danh sách."); }
        return NoContent();
    }
    [HttpGet("overview")]
    public async Task<IActionResult> Overview() => Ok(new { totalUsers = await db.TaiKhoans.CountAsync(), totalStudents = await db.HoSoHocSinhs.CountAsync(), totalTeachers = await db.HoSoGiaoViens.CountAsync() });
}
