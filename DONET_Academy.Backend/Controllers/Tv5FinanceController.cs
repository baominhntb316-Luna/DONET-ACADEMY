using System.ComponentModel.DataAnnotations;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/tv5"), Authorize]
public sealed class Tv5FinanceController(ApplicationDbContext db, IWalletService wallets, IRevenueReportService reports, ICurrentUserService current, IWebHostEnvironment env, IConfiguration config) : ControllerBase
{
    // Mở nạp/rút VietQR Sandbox ở môi trường Development cho cả InMemoryDemo và SQL Server thật (đã được duyệt ở P2)
    // Bản deploy demo (Production) bật riêng bằng Tv5:EnableSandboxPayment=true — tiền nạp là tiền ảo, không qua cổng thật.
    private bool DemoEnabled => (env.IsDevelopment() && config.GetValue<bool>("Tv1:SeedDemo")) || config.GetValue<bool>("Tv5:EnableSandboxPayment");
    private IActionResult DemoUnavailable() => StatusCode(503, new { success = false, message = "Cổng thanh toán Sandbox đang tắt. Bật bằng Tv5__EnableSandboxPayment=true trên backend." });
    [HttpGet("student/wallet"), Authorize(Roles=Tv1Roles.Student)]
    public async Task<IActionResult> StudentWallet(CancellationToken ct)
    {
        int user=current.GetCurrentUserId(), student=current.GetCurrentStudentId();
        var wallet=await wallets.GetOrCreateWalletByUserIdAsync(user,ct);
        var escrows=await db.KhoanTamGius.AsNoTracking().Where(x=>!x.DaGiaiPhong && x.DatLich!.MaHoSoHocSinh==student)
            .Include(x=>x.DatLich).ThenInclude(x=>x!.LichRanhGiaoVien).ThenInclude(x=>x!.MonHoc).ToListAsync(ct);
        return Ok(new StudentWalletDto(wallet,escrows,DemoEnabled));
    }
    [HttpPost("student/topup"), Authorize(Roles=Tv1Roles.Student)]
    public async Task<IActionResult> InitTopup(TopupRequest request,CancellationToken ct)
    {
        if(!DemoEnabled) return DemoUnavailable();
        return Ok(await wallets.KhoiTaoNapTienVietQRAsync(current.GetCurrentUserId(),request.Amount,"VietQR-Demo",ct));
    }
    [HttpPost("student/demo-confirm"), Authorize(Roles=Tv1Roles.Student)]
    public async Task<IActionResult> ConfirmDemo(DemoTopupRequest request,CancellationToken ct)
    {
        if(!DemoEnabled) return DemoUnavailable();
        int user=current.GetCurrentUserId();
        var ownWalletIds = db.ViTiens.Where(x=>x.MaNguoiDung==user).Select(x=>x.MaViTien);
        if(!await db.GiaoDichThanhToans.AnyAsync(x=>x.MaGiaoDichNgoai==request.MaGiaoDichCong && ownWalletIds.Contains(x.MaViTien) && x.PhuongThuc=="VietQR-Demo",ct)) return NotFound();
        return Ok(await wallets.XacThucWebhookNapTienAsync(request.MaGiaoDichCong,request.Amount,request.MaGiaoDichCong,ct));
    }
    [HttpGet("teacher/wallet"), Authorize(Roles=Tv1Roles.Teacher)]
    public async Task<IActionResult> TeacherWallet(CancellationToken ct)
    {
        int teacherId=current.GetCurrentTeacherId(), user=current.GetCurrentUserId();
        var teacher=await db.HoSoGiaoViens.AsNoTracking().Where(x=>x.MaHoSoGiaoVien==teacherId)
            .Select(x=>new HoSoGiaoVien{MaHoSoGiaoVien=x.MaHoSoGiaoVien,TrangThaiDuyet=x.TrangThaiDuyet,NguoiDung=new NguoiDung{HoTen=x.NguoiDung!.HoTen}}).SingleOrDefaultAsync(ct);
        var wallet=await wallets.GetOrCreateWalletByUserIdAsync(user,ct);
        var banks=await db.TaiKhoanNhanTiens.AsNoTracking().Where(x=>x.MaHoSoGiaoVien==teacherId).OrderByDescending(x=>x.MacDinh).ToListAsync(ct);
        var payouts=await db.LenhRutTiens.AsNoTracking().Where(x=>x.MaHoSoGiaoVien==teacherId).Include(x=>x.TaiKhoanNhanTien).OrderByDescending(x=>x.NgayYeuCau).ToListAsync(ct);
        var splits=await db.PhanChiaDoanhThus.AsNoTracking().Include(x=>x.KhoanTamGiu).Where(x=>x.KhoanTamGiu!.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien==teacherId).OrderByDescending(x=>x.NgayQuyetToan).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var rate = await db.ChinhSachHoaHongs
            .Where(x => x.HieuLuc && x.NgayApDung <= now && (x.HieuLucDen == null || x.HieuLucDen > now))
            .OrderByDescending(x => x.NgayApDung)
            .ThenByDescending(x => x.MaChinhSachHoaHong)
            .Select(x => (double?)x.TiLeSanNhan)
            .FirstOrDefaultAsync(ct) ?? 0.20;
        var escrow = await db.KhoanTamGius.AsNoTracking()
            .Where(x => !x.DaGiaiPhong && x.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien == teacherId)
            .Include(x => x.DatLich).ThenInclude(x => x!.LichRanhGiaoVien).ThenInclude(x => x!.MonHoc)
            .OrderByDescending(x => x.NgayGiu).ToListAsync(ct);
        foreach (var bank in banks) bank.SoTaiKhoan = bank.SoTaiKhoanAn;
        foreach (var payout in payouts)
            if (payout.TaiKhoanNhanTien != null) payout.TaiKhoanNhanTien.SoTaiKhoan = payout.TaiKhoanNhanTien.SoTaiKhoanAn;
        return Ok(new TeacherWalletDto(wallet,teacher,banks,payouts,splits,rate,DemoEnabled,escrow));
    }
    [HttpPost("teacher/bank"), Authorize(Roles=Tv1Roles.Teacher)]
    public async Task<IActionResult> AddBank(BankRequest r,CancellationToken ct)
        => Ok(await wallets.ThemTaiKhoanNhanTienAsync(current.GetCurrentTeacherId(),r.TenNganHang,r.SoTaiKhoan,r.TenChuTaiKhoan,r.ChiNhanh,r.MacDinh,ct));
    [HttpPut("teacher/bank/{id:int}/default"), Authorize(Roles=Tv1Roles.Teacher)]
    public async Task<IActionResult> DefaultBank(int id,CancellationToken ct) => Ok(await wallets.DatTaiKhoanMacDinhAsync(current.GetCurrentTeacherId(),id,ct));
    [HttpDelete("teacher/bank/{id:int}"), Authorize(Roles=Tv1Roles.Teacher)]
    public async Task<IActionResult> DeleteBank(int id,CancellationToken ct) => Ok(await wallets.XoaTaiKhoanNhanTienAsync(current.GetCurrentTeacherId(),id,ct));
    [HttpPost("teacher/payout"), Authorize(Roles=Tv1Roles.Teacher)]
    public async Task<IActionResult> RequestPayout(PayoutRequest r,CancellationToken ct)
    {
        if(!DemoEnabled) return DemoUnavailable();
        if(r.SoTien!=decimal.Truncate(r.SoTien)) return BadRequest();
        return Ok(await wallets.YeuCauRutTienAsync(current.GetCurrentTeacherId(),r.MaTaiKhoanNhanTien,r.SoTien,r.GhiChu,ct));
    }
    [HttpGet("admin/payouts"), Authorize(Roles=Tv1Roles.Admin)]
    public async Task<IActionResult> Payouts([FromQuery] TrangThaiLenhRut? status, CancellationToken ct)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value)) return BadRequest(new { message = "Trạng thái lệnh rút không hợp lệ." });
        var rows = await db.LenhRutTiens.AsNoTracking().Where(x => !status.HasValue || x.TrangThai == status)
            .OrderBy(x=>x.TrangThai).ThenByDescending(x=>x.NgayYeuCau)
            .Select(x=>new LenhRutTien{MaLenhRut=x.MaLenhRut,SoTien=x.SoTien,NgayYeuCau=x.NgayYeuCau,NgayXuLy=x.NgayXuLy,AdminXuLy=x.AdminXuLy,TrangThai=x.TrangThai,GhiChu=x.GhiChu,
                TaiKhoanNhanTien=x.TaiKhoanNhanTien,HoSoGiaoVien=new HoSoGiaoVien{NguoiDung=new NguoiDung{HoTen=x.HoSoGiaoVien!.NguoiDung!.HoTen}}}).ToListAsync(ct);
        foreach (var row in rows)
            if (row.TaiKhoanNhanTien != null) row.TaiKhoanNhanTien.SoTaiKhoan = row.TaiKhoanNhanTien.SoTaiKhoanAn;
        return Ok(rows);
    }
    [HttpPost("admin/payouts/{id:int}/review"), Authorize(Roles=Tv1Roles.Admin)]
    public async Task<IActionResult> ReviewPayout(int id,PayoutReviewRequest r,CancellationToken ct)
    {
        if(!DemoEnabled) return DemoUnavailable();
        return Ok(await wallets.DuyetLenhRutTienAsync(id,r.Approve,r.Note,ct,current.GetCurrentUserId()));
    }
    [HttpGet("admin/revenue"), Authorize(Roles=Tv1Roles.Admin)]
    public async Task<IActionResult> AdminRevenue([FromQuery, Range(1,12)] int? thang, [FromQuery, Range(1,9998)] int? nam, CancellationToken ct = default) => Ok(await reports.GetAdminRevenueSummaryAsync(thang, nam, ct));
    [HttpGet("teacher/revenue"), Authorize(Roles=Tv1Roles.Teacher)]
    public async Task<IActionResult> TeacherRevenue([FromQuery, Range(1,12)] int? thang, [FromQuery, Range(1,9998)] int? nam, CancellationToken ct = default) => Ok(await reports.GetTeacherRevenueSummaryAsync(current.GetCurrentTeacherId(), thang, nam, ct));

    [HttpGet("admin/commission"), Authorize(Roles=Tv1Roles.Admin)]
    public async Task<IActionResult> Commission(CancellationToken ct) =>
        Ok(await db.ChinhSachHoaHongs.AsNoTracking()
            .OrderByDescending(x => x.NgayApDung)
            .ThenByDescending(x => x.MaChinhSachHoaHong)
            .ToListAsync(ct));

    [HttpPost("admin/commission"), Authorize(Roles=Tv1Roles.Admin)]
    public async Task<IActionResult> AddCommission(CommissionPolicyRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Name) || r.TeacherPercent < 0 || r.PlatformPercent < 0 || r.TeacherPercent + r.PlatformPercent != 100 || r.Start.Year < 2 || (r.End.HasValue && r.End.Value.Year < 2))
            return BadRequest(new { message = "Tổng tỷ lệ phải bằng 100% và thời gian áp dụng phải hợp lệ." });

        var now = DateTime.UtcNow;
        var todayVn = now.AddHours(7).Date;
        var ngayApDung = r.Start.Date == todayVn
            ? now
            : DateTime.SpecifyKind(r.Start.Date.AddHours(-7), DateTimeKind.Utc);
        DateTime? hieuLucDen = r.End.HasValue
            ? DateTime.SpecifyKind(r.End.Value.Date.AddDays(1).AddHours(-7).AddSeconds(-1), DateTimeKind.Utc)
            : null;

        if (hieuLucDen.HasValue && hieuLucDen.Value <= ngayApDung)
            return BadRequest(new { message = "Ngày kết thúc phải sau thời điểm bắt đầu áp dụng." });

        var policy = new ChinhSachHoaHong
        {
            TenChinhSach = r.Name.Trim(),
            TiLeSanNhan = (double)(r.PlatformPercent / 100m),
            NgayApDung = ngayApDung,
            HieuLucDen = hieuLucDen,
            HieuLuc = r.Enabled
        };

        // Nếu chính sách mới có hiệu lực tại thời điểm hiện tại, tự động đóng các chính sách cũ đang mở để không chồng chéo
        if (policy.HieuLuc && policy.NgayApDung <= now && (policy.HieuLucDen == null || policy.HieuLucDen > now))
        {
            var activeOldPolicies = await db.ChinhSachHoaHongs
                .Where(c => c.HieuLuc && c.NgayApDung <= now && (c.HieuLucDen == null || c.HieuLucDen > now))
                .ToListAsync(ct);

            foreach (var old in activeOldPolicies)
            {
                if (old.NgayApDung >= policy.NgayApDung)
                    old.HieuLuc = false;
                else if (old.HieuLucDen == null || old.HieuLucDen > policy.NgayApDung)
                    old.HieuLucDen = policy.NgayApDung;
            }
        }

        db.ChinhSachHoaHongs.Add(policy);
        await db.SaveChangesAsync(ct);
        return Ok(policy);
    }

    [HttpPost("admin/commission/{id:int}/toggle"), Authorize(Roles = Tv1Roles.Admin)]
    public async Task<IActionResult> ToggleCommission(int id, CancellationToken ct)
    {
        var policy = await db.ChinhSachHoaHongs.FirstOrDefaultAsync(x => x.MaChinhSachHoaHong == id, ct);
        if (policy == null)
            return NotFound(new { success = false, message = "Không tìm thấy chính sách hoa hồng." });

        policy.HieuLuc = !policy.HieuLuc;
        await db.SaveChangesAsync(ct);
        return Ok(policy);
    }
}
