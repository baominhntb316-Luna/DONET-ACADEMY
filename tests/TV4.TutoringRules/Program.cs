using System.Globalization;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

var runner = new Tv4RuleSuiteRunner();
await runner.RunAllAsync();
Console.WriteLine("ALL 15 TV4 TUTORING RULE CASES PASSED");

internal sealed class Tv4RuleSuiteRunner
{
    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"ASSERT FAILED: {message}");
    }

    private static string Stamp(DateTime utc) =>
        utc.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    public async Task RunAllAsync()
    {
        await Case01_SlotDurationBoundsAsync();
        await Case02_OverlapIgnoresCompletedAndCancelledAsync();
        await Case03_WaitingRoomRevokesAttendanceBeforeStartAsync();
        await Case04_InitialNoShowTH1_StudentPresentTeacherAbsentAsync();
        await Case05_InitialNoShowTH2_TeacherPresentStudentAbsentBlocksReviewAsync();
        await Case06_InitialNoShowTH3_BothAbsentAsync();
        await Case07_TabCloseOneMinuteAndLogoutZeroSecondTriggerAsync();
        await Case08_UnilateralTeacherLeaveBefore50PercentRefunds100Async();
        await Case09_UnilateralTeacherLeaveAtOrAfter50PercentRefunds85Async();
        await Case10_UnilateralStudentLeaveSettledAndBlocksReviewAsync();
        await Case11_BothLeftClosesByFirstLeaverTimerRefunds100Async();
        await Case12_Symmetric96PercentExemptionAndReadOnlyClosedViewAsync();
        await Case13_DynamicCancelPolicyEarlyLateTeacherAndRejectMidSessionAsync();
        await Case14_ReviewUpdatesAverageAndCommunityModerationRulesAsync();
        await Case15_WifiLossHeartbeatStalePromotesLikeTabCloseAsync();
    }

    // ------------------------------------------------------------------------
    // Case 1: Thời lượng ca dạy 45..105 phút & giá nguyên hợp lệ
    // ------------------------------------------------------------------------
    private async Task Case01_SlotDurationBoundsAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var baseStart = DateTime.UtcNow.AddHours(2);

        var tooShort = await h.Tutoring.CreateSlotAsync(h.TeacherProfileId,
            new CreateSlotRequest(h.SubjectId, baseStart, baseStart.AddMinutes(44), 150000m));
        Check(!tooShort.Success && tooShort.StatusCode == 400, "Slot 44m must be rejected with 400");

        var tooLong = await h.Tutoring.CreateSlotAsync(h.TeacherProfileId,
            new CreateSlotRequest(h.SubjectId, baseStart, baseStart.AddMinutes(106), 150000m));
        Check(!tooLong.Success && tooLong.StatusCode == 400, "Slot 106m must be rejected with 400");

        var minOk = await h.Tutoring.CreateSlotAsync(h.TeacherProfileId,
            new CreateSlotRequest(h.SubjectId, baseStart, baseStart.AddMinutes(45), 150000m));
        Check(minOk.Success && minOk.StatusCode == 201, "Slot 45m must succeed");

        var maxOk = await h.Tutoring.CreateSlotAsync(h.TeacherProfileId,
            new CreateSlotRequest(h.SubjectId, baseStart.AddHours(3), baseStart.AddHours(3).AddMinutes(105), 150000m));
        Check(maxOk.Success && maxOk.StatusCode == 201, "Slot 105m must succeed");

        Console.WriteLine("PASS Case 01: Slot duration bounds [45..105]m enforced");
    }

    // ------------------------------------------------------------------------
    // Case 2: Ca HoanThanh / DaHuy không chặn mở ca mới trùng khung giờ
    // ------------------------------------------------------------------------
    private async Task Case02_OverlapIgnoresCompletedAndCancelledAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var s1 = DateTime.UtcNow.AddHours(2);
        var e1 = s1.AddMinutes(90);
        h.Db.LichRanhGiaoViens.AddRange(
            new LichRanhGiaoVien { MaHoSoGiaoVien = h.TeacherProfileId, MaMonHoc = h.SubjectId, ThoiGianBatDau = s1, ThoiGianKetThuc = e1, GiaTien = 180000m, TrangThai = TrangThaiLichRanh.HoanThanh },
            new LichRanhGiaoVien { MaHoSoGiaoVien = h.TeacherProfileId, MaMonHoc = h.SubjectId, ThoiGianBatDau = s1, ThoiGianKetThuc = e1, GiaTien = 180000m, TrangThai = TrangThaiLichRanh.DaHuy }
        );
        await h.Db.SaveChangesAsync();

        var allowed = await h.Tutoring.CreateSlotAsync(h.TeacherProfileId,
            new CreateSlotRequest(h.SubjectId, s1, e1, 200000m));
        Check(allowed.Success && allowed.StatusCode == 201, "Overlapping HoanThanh/DaHuy slots must not block new slot");

        var blocked = await h.Tutoring.CreateSlotAsync(h.TeacherProfileId,
            new CreateSlotRequest(h.SubjectId, s1.AddMinutes(15), e1.AddMinutes(15), 200000m));
        Check(!blocked.Success && blocked.StatusCode == 409, "Overlapping Trong slot must be blocked with 409");

        Console.WriteLine("PASS Case 02: Non-blocking overlap against HoanThanh/DaHuy verified");
    }

    // ------------------------------------------------------------------------
    // Case 3: Phòng chờ < startUtc thu hồi điểm danh khi rời / unload > 1p / logout
    // ------------------------------------------------------------------------
    private async Task Case03_WaitingRoomRevokesAttendanceBeforeStartAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(8);
        var b1 = await h.SeedBookedSessionAsync(start, start.AddMinutes(90), 200000m);

        var jStudent = await h.Tutoring.JoinSessionAsync(h.StudentUserId, Tv1Roles.Student, b1.Session.MaPhienHoc);
        Check(jStudent.Success && b1.Session.GioVaoHocSinh.HasValue, "Student joins waiting room < startUtc");

        var lStudent = await h.Tutoring.LeaveSessionAsync(h.StudentUserId, Tv1Roles.Student, b1.Session.MaPhienHoc, isExplicitExit: true);
        Check(lStudent.Success, "Waiting room leave succeeds");

        var refreshed = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).ThenInclude(d => d!.LichRanhGiaoVien).FirstAsync(x => x.MaPhienHoc == b1.Session.MaPhienHoc);
        Check(refreshed.GioVaoHocSinh == null, "Waiting room leave must revoke GioVaoHocSinh");
        Check(refreshed.TrangThai == TrangThaiPhienHoc.ChuaDienRa, "Session reverts to ChuaDienRa when both empty");
        Check(refreshed.DatLich!.TrangThai == TrangThaiDatLich.DaDat && refreshed.DatLich.LichRanhGiaoVien!.TrangThai == TrangThaiLichRanh.DaDat, "Booking and slot revert to DaDat");

        // Nhánh unload > 1p khi vẫn ở < startUtc
        var b2 = await h.SeedBookedSessionAsync(start, start.AddMinutes(90), 200000m);
        b2.Session.GioVaoGiaoVien = DateTime.UtcNow.AddMinutes(-2);
        b2.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b2.Session.GhiChuBuoiHoc = $"[SYS:GV_UNLOAD={Stamp(DateTime.UtcNow.AddSeconds(-70))}]";
        await h.Db.SaveChangesAsync();

        await h.Tutoring.AutoCompleteOverdueSessionsAsync();
        var b2After = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == b2.Session.MaPhienHoc);
        Check(b2After.GioVaoGiaoVien == null && !(b2After.GhiChuBuoiHoc?.Contains("GV_ABSENT") ?? false),
            "Unload > 1m before startUtc revokes waiting-room attendance without absent penalty");

        Console.WriteLine("PASS Case 03: Waiting room < startUtc revocation verified");
    }

    // ------------------------------------------------------------------------
    // Case 4: Trễ 15p đầu giờ TH1 (HS vào, GV vắng) -> VangMat/DaHuy & Hoàn 100%
    // ------------------------------------------------------------------------
    private async Task Case04_InitialNoShowTH1_StudentPresentTeacherAbsentAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-20);
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(70), 200000m);
        b.Session.GioVaoHocSinh = start.AddMinutes(1);
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        await h.Db.SaveChangesAsync();

        var studentBefore = await h.GetBalanceAsync(h.StudentUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var studentAfter = await h.GetBalanceAsync(h.StudentUserId);
        Check(sAfter.TrangThai == TrangThaiPhienHoc.VangMat && sAfter.DatLich!.TrangThai == TrangThaiDatLich.DaHuy, "TH1 closes as VangMat/DaHuy");
        Check(studentAfter.KhaDung == studentBefore.KhaDung + 200000m && studentAfter.DongBang == studentBefore.DongBang - 200000m, "TH1 refunds 100% to student");

        var dto = await h.Tutoring.GetSessionByIdAsync(h.StudentUserId, Tv1Roles.Student, b.Session.MaPhienHoc);
        Check(dto.Success && dto.Data!.NhanTrangThaiDong == "Đã đóng (GV vắng mặt)", "TH1 closed UI label matches");

        Console.WriteLine("PASS Case 04: Initial 15m no-show TH1 (HS present, GV absent -> 100% refund)");
    }

    // ------------------------------------------------------------------------
    // Case 5: Trễ 15p đầu giờ TH2 (GV vào, HS vắng) -> Hoàn thành + Cấm đánh giá
    // ------------------------------------------------------------------------
    private async Task Case05_InitialNoShowTH2_TeacherPresentStudentAbsentBlocksReviewAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-20);
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(70), 200000m);
        b.Session.GioVaoGiaoVien = start.AddMinutes(1);
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        await h.Db.SaveChangesAsync();

        var teacherBefore = await h.GetBalanceAsync(h.TeacherUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var teacherAfter = await h.GetBalanceAsync(h.TeacherUserId);
        Check(sAfter.TrangThai == TrangThaiPhienHoc.DaHoanThanh && sAfter.DatLich!.TrangThai == TrangThaiDatLich.HoanThanh, "TH2 settles as completed");
        Check(teacherAfter.KhaDung == teacherBefore.KhaDung + 160000m, "TH2 pays teacher 80% under default 20% commission");

        var rev = await h.Tutoring.CreateReviewAsync(h.StudentProfileId, new CreateReviewRequest(b.Booking.MaDatLich, 5, "Test"));
        Check(!rev.Success && rev.StatusCode == 400, "TH2 absent student cannot submit review");

        Console.WriteLine("PASS Case 05: Initial 15m no-show TH2 (GV present, HS absent -> paid + blocked review)");
    }

    // ------------------------------------------------------------------------
    // Case 6: Trễ 15p đầu giờ TH3 (Cả 2 cùng vắng) -> VangMat/DaHuy & Hoàn 100%
    // ------------------------------------------------------------------------
    private async Task Case06_InitialNoShowTH3_BothAbsentAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-20);
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(70), 200000m);

        var studentBefore = await h.GetBalanceAsync(h.StudentUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var cancelReq = await h.Db.YeuCauHuyBuois.AsNoTracking().FirstOrDefaultAsync(x => x.MaDatLich == b.Booking.MaDatLich);
        var studentAfter = await h.GetBalanceAsync(h.StudentUserId);
        Check(sAfter.TrangThai == TrangThaiPhienHoc.VangMat && sAfter.DatLich!.TrangThai == TrangThaiDatLich.DaHuy, "TH3 closes as VangMat/DaHuy");
        Check(studentAfter.KhaDung == studentBefore.KhaDung + 200000m, "TH3 refunds 100% to student");
        Check(cancelReq != null && (cancelReq.LyDoHuy?.Contains("Cả giáo viên và học sinh") ?? false), "TH3 records dual-absence reason");

        var dto = await h.Tutoring.GetSessionByIdAsync(h.StudentUserId, Tv1Roles.Student, b.Session.MaPhienHoc);
        Check(dto.Success && dto.Data!.NhanTrangThaiDong == "Đã đóng (cả hai vắng mặt)", "TH3 closed UI label matches");

        Console.WriteLine("PASS Case 06: Initial 15m no-show TH3 (both absent -> 100% refund)");
    }

    // ------------------------------------------------------------------------
    // Case 7: Đóng tab > 1 phút (TryPromoteExpiredUnloadAsync) & Đăng xuất 0 giây
    // ------------------------------------------------------------------------
    private async Task Case07_TabCloseOneMinuteAndLogoutZeroSecondTriggerAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-20);

        // Nhánh đóng tab 65 giây (> 1 phút)
        var bTab = await h.SeedBookedSessionAsync(start, start.AddMinutes(70), 200000m);
        var unloadAt = DateTime.UtcNow.AddSeconds(-65);
        bTab.Session.GioVaoHocSinh = start;
        bTab.Session.GioVaoGiaoVien = start;
        bTab.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        bTab.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        bTab.Slot.TrangThai = TrangThaiLichRanh.DangHoc;
        bTab.Session.GhiChuBuoiHoc = $"[SYS:HS_UNLOAD={Stamp(unloadAt)}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        await h.Tutoring.AutoCompleteOverdueSessionsAsync();
        var sTab = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == bTab.Session.MaPhienHoc);
        Check((sTab.GhiChuBuoiHoc?.Contains("HS_ABSENT=1") ?? false) && (sTab.GhiChuBuoiHoc?.Contains("HS_ROI=") ?? false),
            "Unload > 1m promotes to HS_ABSENT + HS_ROI countdown");

        // Nhánh đăng xuất giữa ca (kích hoạt ngay 0 giây)
        var bOut = await h.SeedBookedSessionAsync(start, start.AddMinutes(70), 200000m);
        bOut.Session.GioVaoHocSinh = start;
        bOut.Session.GioVaoGiaoVien = start;
        bOut.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        bOut.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        bOut.Slot.TrangThai = TrangThaiLichRanh.DangHoc;
        bOut.Session.GhiChuBuoiHoc = "[SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        var affected = await h.Tutoring.HandleUserLoggedOutAsync(h.TeacherUserId);
        Check(affected >= 1, "Logout triggers immediate absent leave state");
        var sOut = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == bOut.Session.MaPhienHoc);
        Check((sOut.GhiChuBuoiHoc?.Contains("GV_ABSENT=1") ?? false) && (sOut.GhiChuBuoiHoc?.Contains("GV_ROI=") ?? false),
            "Logout stamps GV_ABSENT=1 and GV_ROI immediately");

        Console.WriteLine("PASS Case 07: Tab close (1m) and logout (0s) triggers verified");
    }

    // ------------------------------------------------------------------------
    // Case 8: GV rời đơn phương >= 10p trước 50% thời lượng (HS ở lại) -> Hoàn 100%
    // ------------------------------------------------------------------------
    private async Task Case08_UnilateralTeacherLeaveBefore50PercentRefunds100Async()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-35); // ca 90p, GV rời ở phút 10 (< 50%), đã quá 10p
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(55), 200000m);
        b.Session.GioVaoHocSinh = start;
        b.Session.GioVaoGiaoVien = start;
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        b.Session.GhiChuBuoiHoc = $"[SYS:GV_ROI={Stamp(start.AddMinutes(10))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        var hsBefore = await h.GetBalanceAsync(h.StudentUserId);
        var gvBefore = await h.GetBalanceAsync(h.TeacherUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var hsAfter = await h.GetBalanceAsync(h.StudentUserId);
        var gvAfter = await h.GetBalanceAsync(h.TeacherUserId);
        Check(sAfter.TrangThai == TrangThaiPhienHoc.VangMat && sAfter.DatLich!.TrangThai == TrangThaiDatLich.DaHuy, "GV leave < 50% closes as VangMat/DaHuy");
        Check(hsAfter.KhaDung == hsBefore.KhaDung + 200000m && gvAfter.KhaDung == gvBefore.KhaDung, "GV leave < 50% refunds 100% to student and pays 0 to teacher");

        Console.WriteLine("PASS Case 08: Unilateral GV leave >= 10m before 50% refunds 100%");
    }

    // ------------------------------------------------------------------------
    // Case 9: GV rời đơn phương >= 10p từ >= 50% (< 96%) (HS ở lại) -> Hoàn 85% / Chia 15%
    // ------------------------------------------------------------------------
    private async Task Case09_UnilateralTeacherLeaveAtOrAfter50PercentRefunds85Async()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-70); // ca 90p (50% = 45p, 96% = 86.4p). GV rời lúc +55p, nay đã +70p (>= 10p)
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(90), 200000m);
        b.Session.GioVaoHocSinh = start;
        b.Session.GioVaoGiaoVien = start;
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        b.Session.GhiChuBuoiHoc = $"[SYS:GV_ROI={Stamp(start.AddMinutes(55))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        var hsBefore = await h.GetBalanceAsync(h.StudentUserId);
        var gvBefore = await h.GetBalanceAsync(h.TeacherUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var hsAfter = await h.GetBalanceAsync(h.StudentUserId);
        var gvAfter = await h.GetBalanceAsync(h.TeacherUserId);
        // 200.000 * 85% = 170.000đ hoàn HS; 30.000đ còn lại * 80% = 24.000đ cho GV (6.000đ cho Sàn)
        Check(sAfter.TrangThai == TrangThaiPhienHoc.VangMat && sAfter.DatLich!.TrangThai == TrangThaiDatLich.DaHuy, "GV leave >= 50% closes as VangMat/DaHuy");
        Check(hsAfter.KhaDung == hsBefore.KhaDung + 170000m, $"HS must receive 85% (170,000d), got +{hsAfter.KhaDung - hsBefore.KhaDung}");
        Check(gvAfter.KhaDung == gvBefore.KhaDung + 24000m, $"GV must receive 80% of remaining 15% (24,000d), got +{gvAfter.KhaDung - gvBefore.KhaDung}");

        Console.WriteLine("PASS Case 09: Unilateral GV leave >= 10m at/after 50% refunds 85% and splits 15%");
    }

    // ------------------------------------------------------------------------
    // Case 10: HS rời đơn phương >= 10p (GV ở lại chờ) -> Hoàn thành + HS_DROPPED=1 chặn review
    // ------------------------------------------------------------------------
    private async Task Case10_UnilateralStudentLeaveSettledAndBlocksReviewAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-30);
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(60), 200000m);
        b.Session.GioVaoHocSinh = start;
        b.Session.GioVaoGiaoVien = start;
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        b.Session.GhiChuBuoiHoc = $"[SYS:HS_ROI={Stamp(start.AddMinutes(10))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        var gvBefore = await h.GetBalanceAsync(h.TeacherUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var gvAfter = await h.GetBalanceAsync(h.TeacherUserId);
        Check(sAfter.TrangThai == TrangThaiPhienHoc.DaHoanThanh && sAfter.DatLich!.TrangThai == TrangThaiDatLich.HoanThanh, "HS dropped settles as HoanThanh");
        Check(gvAfter.KhaDung == gvBefore.KhaDung + 160000m, "GV receives full 80% settlement when HS drops");

        var dto = await h.Tutoring.GetSessionByIdAsync(h.StudentUserId, Tv1Roles.Student, b.Session.MaPhienHoc);
        Check(dto.Success && dto.Data!.NhanTrangThaiDong == "Đã đóng (HS rời phòng)" && !dto.Data.CoTheDanhGia, "HS dropped label & review blocked");

        var rev = await h.Tutoring.CreateReviewAsync(h.StudentProfileId, new CreateReviewRequest(b.Booking.MaDatLich, 4, "Test"));
        Check(!rev.Success && rev.StatusCode == 400, "CreateReviewAsync rejects HS_DROPPED=1");

        Console.WriteLine("PASS Case 10: Unilateral HS leave >= 10m settles teacher and blocks review");
    }

    // ------------------------------------------------------------------------
    // Case 11: Cả hai cùng rời phòng (BothLeft) -> Chốt theo người rời trước, hoàn 100%
    // ------------------------------------------------------------------------
    private async Task Case11_BothLeftClosesByFirstLeaverTimerRefunds100Async()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-70); // ca 90p: GV rời +55p (>50%!), HS rời +58p, nay +70p (> +55p + 10p!)
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(90), 200000m);
        b.Session.GioVaoHocSinh = start;
        b.Session.GioVaoGiaoVien = start;
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        b.Session.GhiChuBuoiHoc = $"[SYS:GV_ROI={Stamp(start.AddMinutes(55))}] [SYS:HS_ROI={Stamp(start.AddMinutes(58))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        var hsBefore = await h.GetBalanceAsync(h.StudentUserId);
        var gvBefore = await h.GetBalanceAsync(h.TeacherUserId);
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var sAfter = await h.Db.PhienHoc1V1s.AsNoTracking().Include(x => x.DatLich).FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        var hsAfter = await h.GetBalanceAsync(h.StudentUserId);
        var gvAfter = await h.GetBalanceAsync(h.TeacherUserId);
        Check(sAfter.TrangThai == TrangThaiPhienHoc.VangMat && sAfter.DatLich!.TrangThai == TrangThaiDatLich.DaHuy, "BothLeft closes as VangMat/DaHuy");
        Check(hsAfter.KhaDung == hsBefore.KhaDung + 200000m && gvAfter.KhaDung == gvBefore.KhaDung, "BothLeft refunds 100% even though GV left after 50%");

        var dto = await h.Tutoring.GetSessionByIdAsync(h.StudentUserId, Tv1Roles.Student, b.Session.MaPhienHoc);
        Check(dto.Success && dto.Data!.NhanTrangThaiDong == "Đã đóng (cả hai rời phòng)", "BothLeft label matches UI expectation");

        Console.WriteLine("PASS Case 11: BothLeft follows first leaver 10m timer and refunds 100%");
    }

    // ------------------------------------------------------------------------
    // Case 12: Miễn phạt đối xứng >= 96% cho cả GV & HS + Xem chỉ đọc ca đóng
    // ------------------------------------------------------------------------
    private async Task Case12_Symmetric96PercentExemptionAndReadOnlyClosedViewAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        // Ca 100 phút, đã trôi 97 phút (97% > 96%)
        var start = DateTime.UtcNow.AddMinutes(-97);
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(100), 200000m);
        b.Session.GioVaoHocSinh = start;
        b.Session.GioVaoGiaoVien = start;
        b.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        b.Session.GhiChuBuoiHoc = "[SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        var lStudent = await h.Tutoring.LeaveSessionAsync(h.StudentUserId, Tv1Roles.Student, b.Session.MaPhienHoc, isExplicitExit: true);
        var lTeacher = await h.Tutoring.LeaveSessionAsync(h.TeacherUserId, Tv1Roles.Teacher, b.Session.MaPhienHoc, isExplicitExit: true);
        Check(lStudent.Success && lTeacher.Success, "Both HS and GV can leave at >= 96%");

        var sMid = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == b.Session.MaPhienHoc);
        Check(!(sMid.GhiChuBuoiHoc?.Contains("HS_ROI=") ?? false) && !(sMid.GhiChuBuoiHoc?.Contains("GV_ROI=") ?? false),
            "Neither HS nor GV gets leave penalty after >= 96%");

        // Xem chỉ đọc ca đóng do GV vi phạm
        var startClosed = DateTime.UtcNow.AddMinutes(-35);
        var bClosed = await h.SeedBookedSessionAsync(startClosed, startClosed.AddMinutes(90), 200000m);
        bClosed.Session.GioVaoHocSinh = startClosed;
        bClosed.Session.GioVaoGiaoVien = startClosed;
        bClosed.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        bClosed.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        bClosed.Session.GhiChuBuoiHoc = $"[SYS:GV_ROI={Stamp(startClosed.AddMinutes(5))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var readClosedHs = await h.Tutoring.GetSessionByIdAsync(h.StudentUserId, Tv1Roles.Student, bClosed.Session.MaPhienHoc);
        Check(readClosedHs.Success && readClosedHs.Data!.CoViPhamHoacVangMat && !readClosedHs.Data.CoTheDanhGia
            && readClosedHs.Data.NhanTrangThaiDong == "Đã đóng (GV rời phòng)",
            "Student can read closed violation session details with correct label");

        Console.WriteLine("PASS Case 12: Symmetric >= 96% exemption & read-only closed view verified");
    }

    // ------------------------------------------------------------------------
    // Case 13: Chính sách hủy động (HS đúng hạn 50% / trễ hạn 0% / GV hủy / Admin từ chối giữa ca / chống spam -15p)
    // ------------------------------------------------------------------------
    private async Task Case13_DynamicCancelPolicyEarlyLateTeacherAndRejectMidSessionAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();

        // Cập nhật chính sách mới: trước 24h hoàn 50%
        var polRes = await h.Cancellation.UpdatePolicyAsync(new UpdateCancelPolicyRequest("Chính sách 24h - 50%", 24, 0.5, "Hoàn nửa"));
        Check(polRes.Success && polRes.StatusCode == 201, "Admin creates dynamic 24h/50% cancel policy");

        // 1) HS hủy sớm (>= 24h): hoàn 50% (100k), phần còn lại 100k chia GV 80k / Sàn 20k
        var bEarly = await h.SeedBookedSessionAsync(DateTime.UtcNow.AddHours(30), DateTime.UtcNow.AddHours(30).AddMinutes(90), 200000m, polRes.Data!.MaChinhSachHuy);
        var hsBefore1 = await h.GetBalanceAsync(h.StudentUserId);
        var gvBefore1 = await h.GetBalanceAsync(h.TeacherUserId);

        var cEarly = await h.Cancellation.RequestCancellationAsync(h.StudentUserId, Tv1Roles.Student, new CreateCancellationRequest(bEarly.Booking.MaDatLich, "Xin hủy sớm đúng hạn"));
        Check(cEarly.Success && cEarly.Data!.DungHan && cEarly.Data.SoTienDuocHoan == 100000m, "Early cancel calculates 50% refund");

        var rEarly = await h.Cancellation.ReviewCancellationAsync(h.AdminUserId, cEarly.Data!.MaYeuCauHuy, new ReviewCancellationRequest(true, "Duyệt"));
        Check(rEarly.Success, "Admin approves early partial refund");
        Check((await h.GetBalanceAsync(h.StudentUserId)).KhaDung == hsBefore1.KhaDung + 100000m, "HS gets 50% refund");
        Check((await h.GetBalanceAsync(h.TeacherUserId)).KhaDung == gvBefore1.KhaDung + 80000m, "GV gets 80% of remaining 50%");

        // 2) HS hủy muộn (< 24h): hoàn 0đ, GV nhận 80% của 200k = 160k
        var bLate = await h.SeedBookedSessionAsync(DateTime.UtcNow.AddHours(5), DateTime.UtcNow.AddHours(5).AddMinutes(90), 200000m, polRes.Data.MaChinhSachHuy);
        var gvBefore2 = await h.GetBalanceAsync(h.TeacherUserId);
        var cLate = await h.Cancellation.RequestCancellationAsync(h.StudentUserId, Tv1Roles.Student, new CreateCancellationRequest(bLate.Booking.MaDatLich, "Xin hủy muộn"));
        Check(cLate.Success && !cLate.Data!.DungHan && cLate.Data.SoTienDuocHoan == 0m, "Late cancel yields 0 refund");
        var rLate = await h.Cancellation.ReviewCancellationAsync(h.AdminUserId, cLate.Data!.MaYeuCauHuy, new ReviewCancellationRequest(true, "Duyệt"));
        Check(rLate.Success && (await h.GetBalanceAsync(h.TeacherUserId)).KhaDung == gvBefore2.KhaDung + 160000m, "Late cancel settles 80% to teacher");

        // 3) Admin từ chối hủy giữa ca của GV -> tự gắn [SYS:GV_ROI=now]
        var startMid = DateTime.UtcNow.AddMinutes(-20);
        var bMid = await h.SeedBookedSessionAsync(startMid, startMid.AddMinutes(70), 200000m, polRes.Data.MaChinhSachHuy);
        bMid.Session.GioVaoGiaoVien = startMid;
        bMid.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        bMid.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        await h.Db.SaveChangesAsync();

        var cGvMid = await h.Cancellation.RequestCancellationAsync(h.TeacherUserId, Tv1Roles.Teacher, new CreateCancellationRequest(bMid.Booking.MaDatLich, "Xin hủy khẩn giữa ca"));
        Check(cGvMid.Success && cGvMid.Data!.SoTienDuocHoan == 200000m, "Teacher cancel proposes 100% refund");
        var rejectGv = await h.Cancellation.ReviewCancellationAsync(h.AdminUserId, cGvMid.Data!.MaYeuCauHuy, new ReviewCancellationRequest(false, "Tiếp tục dạy"));
        Check(rejectGv.Success, "Admin rejects teacher mid-session cancel");
        var sMidAfter = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == bMid.Session.MaPhienHoc);
        Check(sMidAfter.GhiChuBuoiHoc?.Contains("GV_ROI=") ?? false, "Rejecting mid-session GV cancel stamps GV_ROI");

        // 4) Chống spam hủy lại trong vòng 15 phút trước giờ học sau khi đã bị từ chối
        var bSpam = await h.SeedBookedSessionAsync(DateTime.UtcNow.AddMinutes(10), DateTime.UtcNow.AddMinutes(100), 200000m, polRes.Data.MaChinhSachHuy);
        var cSpam1 = await h.Cancellation.RequestCancellationAsync(h.StudentUserId, Tv1Roles.Student, new CreateCancellationRequest(bSpam.Booking.MaDatLich, "Lần 1 xin hủy"));
        Check(cSpam1.Success, "First cancel request succeeds");
        await h.Cancellation.ReviewCancellationAsync(h.AdminUserId, cSpam1.Data!.MaYeuCauHuy, new ReviewCancellationRequest(false, "Từ chối"));
        var cSpam2 = await h.Cancellation.RequestCancellationAsync(h.StudentUserId, Tv1Roles.Student, new CreateCancellationRequest(bSpam.Booking.MaDatLich, "Spam xin hủy lại"));
        Check(!cSpam2.Success && cSpam2.StatusCode == 409, "Re-submitting within 15m after rejection returns 409");

        Console.WriteLine("PASS Case 13: Dynamic cancellation matrix, mid-session GV reject stamp & anti-spam verified");
    }

    // ------------------------------------------------------------------------
    // Case 14: Đánh giá cập nhật DanhGiaTB + Cộng đồng & Kiểm duyệt báo cáo
    // ------------------------------------------------------------------------
    private async Task Case14_ReviewUpdatesAverageAndCommunityModerationRulesAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();
        var start = DateTime.UtcNow.AddMinutes(-100);
        var b = await h.SeedBookedSessionAsync(start, start.AddMinutes(90), 200000m);
        b.Session.GioVaoHocSinh = start;
        b.Session.GioVaoGiaoVien = start;
        b.Session.TrangThai = TrangThaiPhienHoc.DaHoanThanh;
        b.Session.DaHoanThanhNghiemThu = true;
        b.Booking.TrangThai = TrangThaiDatLich.HoanThanh;
        b.Slot.TrangThai = TrangThaiLichRanh.HoanThanh;
        await h.Db.SaveChangesAsync();

        var r1 = await h.Tutoring.CreateReviewAsync(h.StudentProfileId, new CreateReviewRequest(b.Booking.MaDatLich, 4, "Rất tốt"));
        Check(r1.Success && r1.Data!.SoSao == 4, "Valid review succeeds");
        var rDup = await h.Tutoring.CreateReviewAsync(h.StudentProfileId, new CreateReviewRequest(b.Booking.MaDatLich, 5, "Lặp"));
        Check(!rDup.Success && rDup.StatusCode == 409, "Duplicate review blocked with 409");

        var gvProfile = await h.Db.HoSoGiaoViens.AsNoTracking().FirstAsync(x => x.MaHoSoGiaoVien == h.TeacherProfileId);
        Check(Math.Abs(gvProfile.DanhGiaTB - 4.0) < 0.001, "DanhGiaTB updated cleanly to 4.0");

        // Cộng đồng & Kiểm duyệt: Bỏ qua (hideContent=false) KHÔNG đóng report khác cùng đối tượng
        var post = await h.Community.CreatePostAsync(h.StudentUserId, new CreatePostRequest("Bài hỏi đáp Toán 12", "Nội dung hỏi bài chi tiết trên diễn đàn."));
        Check(post.Success, "Post created");
        var rep1 = await h.Community.CreateReportAsync(h.TeacherUserId, new CreateReportRequest("BaiDang", post.Data!.MaBaiDang, "Báo cáo 1 kiểm thử"));
        var rep2 = await h.Community.CreateReportAsync(h.AdminUserId, new CreateReportRequest("BaiDang", post.Data.MaBaiDang, "Báo cáo 2 kiểm thử"));
        Check(rep1.Success && rep2.Success, "Two reports created on same post");

        var dismiss1 = await h.Community.ResolveReportAsync(h.AdminUserId, rep1.Data!.MaBaoCao, new ResolveReportRequest(false, "Không vi phạm"));
        Check(dismiss1.Success, "Dismissing rep1 succeeds");
        var rep2Db = await h.Db.BaoCaoViPhams.AsNoTracking().FirstAsync(x => x.MaBaoCao == rep2.Data!.MaBaoCao);
        Check(rep2Db.TrangThai == TrangThaiBaoCao.ChoXuLy, "Dismissing one report must NOT bulk-close sibling reports");

        // Khóa tài khoản GV qua ResolveReportAsync: hủy slot Trong & hoàn 100% booking DaDat tương lai
        var bFuture = await h.SeedBookedSessionAsync(DateTime.UtcNow.AddDays(2), DateTime.UtcNow.AddDays(2).AddMinutes(90), 200000m);
        var hsBeforeBan = await h.GetBalanceAsync(h.StudentUserId);
        var repBan = await h.Community.CreateReportAsync(h.StudentUserId, new CreateReportRequest("NguoiDung", h.TeacherUserId, "Vi phạm quy chế giảng dạy"));
        var banRes = await h.Community.ResolveReportAsync(h.AdminUserId, repBan.Data!.MaBaoCao, new ResolveReportRequest(true, "Khóa tài khoản GV"));
        Check(banRes.Success, "Banning user succeeds");

        var bFutureAfter = await h.Db.DatLichs.AsNoTracking().FirstAsync(x => x.MaDatLich == bFuture.Booking.MaDatLich);
        var bPastAfter = await h.Db.DatLichs.AsNoTracking().FirstAsync(x => x.MaDatLich == b.Booking.MaDatLich);
        Check(bFutureAfter.TrangThai == TrangThaiDatLich.DaHuy, "Future DaDat booking cancelled on teacher ban");
        Check(bPastAfter.TrangThai == TrangThaiDatLich.HoanThanh, "Already-completed past booking untouched on teacher ban");
        Check((await h.GetBalanceAsync(h.StudentUserId)).KhaDung == hsBeforeBan.KhaDung + 200000m, "Ban refunds 100% future escrow to student");

        Console.WriteLine("PASS Case 14: Review average & community moderation rules verified");
    }

    // ------------------------------------------------------------------------
    // Case 15: Mất Wi-Fi / mất nhịp KeepAlive (>= 75s) -> tự chuyển _UNLOAD như Đóng tab & miễn phạt >= 96%
    // ------------------------------------------------------------------------
    private async Task Case15_WifiLossHeartbeatStalePromotesLikeTabCloseAsync()
    {
        await using var h = await Tv4Harness.CreateAsync();

        // 1) Trong giờ học (< 96%): HS mất Wi-Fi (HS_ALIVE cũ 80s >= 75s) -> chuyển _UNLOAD & hiện TamMatKetNoi ngay
        var start = DateTime.UtcNow.AddMinutes(-20);
        var bWifi = await h.SeedBookedSessionAsync(start, start.AddMinutes(90), 200000m);
        bWifi.Session.GioVaoHocSinh = start;
        bWifi.Session.GioVaoGiaoVien = start;
        bWifi.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        bWifi.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        bWifi.Slot.TrangThai = TrangThaiLichRanh.DangHoc;
        bWifi.Session.GhiChuBuoiHoc = $"[SYS:HS_ALIVE={Stamp(DateTime.UtcNow.AddSeconds(-80))}] [SYS:GV_ALIVE={Stamp(DateTime.UtcNow.AddSeconds(-10))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var afterDetect = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == bWifi.Session.MaPhienHoc);
        Check((afterDetect.GhiChuBuoiHoc?.Contains("HS_UNLOAD=") ?? false) && !(afterDetect.GhiChuBuoiHoc?.Contains("HS_ALIVE=") ?? false),
            "Stale HS_ALIVE >= 75s promotes to HS_UNLOAD like tab close");

        var dtoDisconnected = await h.Tutoring.GetSessionByIdAsync(h.TeacherUserId, Tv1Roles.Teacher, bWifi.Session.MaPhienHoc);
        Check(dtoDisconnected.Success && dtoDisconnected.Data!.HocSinhTamMatKetNoi && !dtoDisconnected.Data.HocSinhDaRoiPhong,
            "Partner sees HocSinhTamMatKetNoi=true immediately before 1m expires");

        // 2) Nếu có Wi-Fi trở lại trước 1 phút -> KeepAliveSessionAsync tự phục hồi sạch _UNLOAD
        var recover = await h.Tutoring.KeepAliveSessionAsync(h.StudentUserId, Tv1Roles.Student, bWifi.Session.MaPhienHoc);
        Check(recover.Success && !recover.Data!.HocSinhTamMatKetNoi && (recover.Data.GhiChuBuoiHoc == null || !recover.Data.GhiChuBuoiHoc.Contains("HS_UNLOAD")),
            "KeepAlive within 1m recovery window clears HS_UNLOAD cleanly");

        // 3) Nếu mất Wi-Fi quá 1 phút sau khi đã gắn _UNLOAD -> Pass 0 chuyển thành _ABSENT + _ROI 10 phút
        var tracked = await h.Db.PhienHoc1V1s.FirstAsync(x => x.MaPhienHoc == bWifi.Session.MaPhienHoc);
        tracked.GhiChuBuoiHoc = $"[SYS:HS_UNLOAD={Stamp(DateTime.UtcNow.AddSeconds(-65))}] [SYS:GV_ALIVE={Stamp(DateTime.UtcNow.AddSeconds(-10))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();
        await h.Tutoring.AutoCompleteOverdueSessionsAsync();

        var afterOneMin = await h.Tutoring.GetSessionByIdAsync(h.TeacherUserId, Tv1Roles.Teacher, bWifi.Session.MaPhienHoc);
        Check(afterOneMin.Success && afterOneMin.Data!.HocSinhDaRoiPhong,
            "Unrecovered Wi-Fi drop after 1m confirmation enters 10m leave countdown");

        // 4) Đã đạt >= 96% thời lượng (GV_ALIVE ở +96.5p trên ca 100p, cũ 90s) -> chỉ xóa _ALIVE, miễn phạt
        var start96 = DateTime.UtcNow.AddMinutes(-99);
        var b96 = await h.SeedBookedSessionAsync(start96, start96.AddMinutes(100), 200000m);
        b96.Session.GioVaoHocSinh = start96;
        b96.Session.GioVaoGiaoVien = start96;
        b96.Session.TrangThai = TrangThaiPhienHoc.DangDienRa;
        b96.Booking.TrangThai = TrangThaiDatLich.DangDienRa;
        b96.Slot.TrangThai = TrangThaiLichRanh.DangHoc;
        b96.Session.GhiChuBuoiHoc = $"[SYS:GV_ALIVE={Stamp(start96.AddMinutes(96).AddSeconds(30))}] [SYS:STARTED_OK=1]";
        await h.Db.SaveChangesAsync();

        await h.Tutoring.AutoCompleteOverdueSessionsAsync();
        var s96After = await h.Db.PhienHoc1V1s.AsNoTracking().FirstAsync(x => x.MaPhienHoc == b96.Session.MaPhienHoc);
        Check(!(s96After.GhiChuBuoiHoc?.Contains("GV_ALIVE=") ?? false) && !(s96After.GhiChuBuoiHoc?.Contains("GV_UNLOAD=") ?? false),
            "Heartbeat stale after >= 96% threshold must clear _ALIVE without penalty");

        Console.WriteLine("PASS Case 15: Wi-Fi loss heartbeat timeout, 1m recovery & >= 96% exemption verified");
    }

    // ------------------------------------------------------------------------
    // Test Harness & Stubs
    // ------------------------------------------------------------------------
    private sealed class Tv4Harness : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public WalletService Wallet { get; }
        public TutoringService Tutoring { get; }
        public CancellationService Cancellation { get; }
        public CommunityService Community { get; }

        public int AdminUserId { get; private set; }
        public int StudentUserId { get; private set; }
        public int StudentProfileId { get; private set; }
        public int TeacherUserId { get; private set; }
        public int TeacherProfileId { get; private set; }
        public int SubjectId { get; private set; }
        public int DefaultCancelPolicyId { get; private set; }

        private Tv4Harness(ApplicationDbContext db)
        {
            Db = db;
            Wallet = new WalletService(db);
            var notify = new NoopNotificationService();
            var eligibility = new AlwaysEligibleTeacherService();
            Tutoring = new TutoringService(db, eligibility, Wallet, notify, NullLogger<TutoringService>.Instance);
            Cancellation = new CancellationService(db, Wallet, notify, NullLogger<CancellationService>.Instance);
            Community = new CommunityService(db, Wallet, notify, NullLogger<CommunityService>.Instance);
        }

        public static async Task<Tv4Harness> CreateAsync()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("tv4-rules-" + Guid.NewGuid())
                .Options;
            var db = new ApplicationDbContext(options);
            var h = new Tv4Harness(db);
            await h.SeedBaseAsync();
            return h;
        }

        private async Task SeedBaseAsync()
        {
            var adminRole = new VaiTro { TenVaiTro = Tv1Roles.Admin };
            var accAdmin = new TaiKhoan { TenDangNhap = "admin", Email = "admin@test.local", MatKhauHash = "x", TrangThai = true };
            var accStudent = new TaiKhoan { TenDangNhap = "student", Email = "hs@test.local", MatKhauHash = "x", TrangThai = true };
            var accTeacher = new TaiKhoan { TenDangNhap = "teacher", Email = "gv@test.local", MatKhauHash = "x", TrangThai = true };
            Db.VaiTros.Add(adminRole);
            Db.TaiKhoans.AddRange(accAdmin, accStudent, accTeacher);
            await Db.SaveChangesAsync();

            Db.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro { MaTaiKhoan = accAdmin.MaTaiKhoan, MaVaiTro = adminRole.MaVaiTro });

            var uAdmin = new NguoiDung { MaTaiKhoan = accAdmin.MaTaiKhoan, HoTen = "Admin Test" };
            var uStudent = new NguoiDung { MaTaiKhoan = accStudent.MaTaiKhoan, HoTen = "Học Sinh Test" };
            var uTeacher = new NguoiDung { MaTaiKhoan = accTeacher.MaTaiKhoan, HoTen = "Giáo Viên Test" };
            Db.NguoiDungs.AddRange(uAdmin, uStudent, uTeacher);
            await Db.SaveChangesAsync();

            var hs = new HoSoHocSinh { MaNguoiDung = uStudent.MaNguoiDung };
            var gv = new HoSoGiaoVien { MaNguoiDung = uTeacher.MaNguoiDung, TrangThaiDuyet = TrangThaiHoSoGiaoVien.DaDuyet, DanhGiaTB = 5.0 };
            Db.HoSoHocSinhs.Add(hs);
            Db.HoSoGiaoViens.Add(gv);

            var subject = new MonHoc { TenMonHoc = "Toán học", TrangThai = true };
            Db.MonHocs.Add(subject);

            var cancelPol = new ChinhSachHuy { TenChinhSach = "Mặc định 48h hoàn 100%", SoGioTruocBuoiHoc = 48, TiLeHoanTien = 1.0, HieuLucTu = DateTime.UtcNow.AddDays(-5), TrangThai = true };
            var commPol = new ChinhSachHoaHong { TenChinhSach = "Sàn 20%", TiLeSanNhan = 0.20, NgayApDung = DateTime.UtcNow.AddDays(-5), HieuLuc = true };
            Db.ChinhSachHuys.Add(cancelPol);
            Db.ChinhSachHoaHongs.Add(commPol);

            Db.ViTiens.AddRange(
                new ViTien { MaNguoiDung = uStudent.MaNguoiDung, SoDuKhaDung = 2_000_000m, SoDuDongBang = 0m },
                new ViTien { MaNguoiDung = uTeacher.MaNguoiDung, SoDuKhaDung = 0m, SoDuDongBang = 0m }
            );
            await Db.SaveChangesAsync();

            AdminUserId = uAdmin.MaNguoiDung;
            StudentUserId = uStudent.MaNguoiDung;
            StudentProfileId = hs.MaHoSoHocSinh;
            TeacherUserId = uTeacher.MaNguoiDung;
            TeacherProfileId = gv.MaHoSoGiaoVien;
            SubjectId = subject.MaMonHoc;
            DefaultCancelPolicyId = cancelPol.MaChinhSachHuy;
        }

        public async Task<(LichRanhGiaoVien Slot, DatLich Booking, PhienHoc1V1 Session)> SeedBookedSessionAsync(
            DateTime startUtc, DateTime endUtc, decimal price, int? cancelPolicyId = null)
        {
            var slot = new LichRanhGiaoVien
            {
                MaHoSoGiaoVien = TeacherProfileId,
                MaMonHoc = SubjectId,
                ThoiGianBatDau = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc),
                ThoiGianKetThuc = DateTime.SpecifyKind(endUtc, DateTimeKind.Utc),
                GiaTien = price,
                TrangThai = TrangThaiLichRanh.DaDat
            };
            Db.LichRanhGiaoViens.Add(slot);
            await Db.SaveChangesAsync();

            var booking = new DatLich
            {
                MaHoSoHocSinh = StudentProfileId,
                MaLichRanh = slot.MaLichRanh,
                MaChinhSachHuy = cancelPolicyId ?? DefaultCancelPolicyId,
                GiaTien = price,
                TrangThai = TrangThaiDatLich.DaDat,
                ThoiGianDat = DateTime.UtcNow.AddDays(-3)
            };
            Db.DatLichs.Add(booking);
            await Db.SaveChangesAsync();

            var hold = await Wallet.TamGiuTienDatLichAsync(StudentProfileId, booking.MaDatLich, price);
            Check(hold.Success, "Seed escrow failed: " + hold.Message);

            var session = new PhienHoc1V1
            {
                MaDatLich = booking.MaDatLich,
                MaPhong = $"DONET-{booking.MaDatLich}-TEST01",
                LinkPhongHoc = $"/Classroom/Room/{booking.MaDatLich}",
                TrangThai = TrangThaiPhienHoc.ChuaDienRa,
                DaHoanThanhNghiemThu = false
            };
            Db.PhienHoc1V1s.Add(session);
            await Db.SaveChangesAsync();

            return (slot, booking, session);
        }

        public async Task<(decimal KhaDung, decimal DongBang)> GetBalanceAsync(int userId)
        {
            var w = await Db.ViTiens.AsNoTracking().FirstAsync(x => x.MaNguoiDung == userId);
            return (w.SoDuKhaDung, w.SoDuDongBang);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed class AlwaysEligibleTeacherService : ITeacherEligibilityService
    {
        public Task<bool> CanTeachAsync(int maHoSoGiaoVien, int maMonHoc, CancellationToken ct = default) => Task.FromResult(true);
        public Task<List<LookupDto>> TeachingSubjectsAsync(int teacherId, CancellationToken ct = default) => Task.FromResult(new List<LookupDto>());
    }

    private sealed class NoopNotificationService : INotificationService
    {
        public Task TaoThongBaoAsync(int maNguoiDung, string tieuDe, string noiDung, string? linkLienKet = null) => Task.CompletedTask;
    }
}
