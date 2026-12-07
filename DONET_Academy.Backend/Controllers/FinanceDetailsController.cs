using System.Text.RegularExpressions;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/finance"), Authorize]
public sealed class FinanceDetailsController(ApplicationDbContext db, ICurrentUserService current) : ControllerBase
{
    [HttpGet("admin/wallets"), Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<List<WalletSummaryDto>>> Wallets(CancellationToken ct) => Ok(await db.ViTiens.AsNoTracking()
        .OrderBy(x => x.MaViTien)
        .Select(x => new WalletSummaryDto(x.MaViTien, x.MaNguoiDung, x.NguoiDung!.HoTen, x.SoDuKhaDung, x.SoDuDongBang, x.NgayCapNhat)).ToListAsync(ct));

    [HttpGet("admin/wallets/{id:int}"), Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<WalletLedgerDto>> Wallet(int id, CancellationToken ct)
    {
        var wallet = await db.ViTiens.AsNoTracking().Where(x => x.MaViTien == id)
            .Select(x => new WalletSummaryDto(x.MaViTien, x.MaNguoiDung, x.NguoiDung!.HoTen, x.SoDuKhaDung, x.SoDuDongBang, x.NgayCapNhat)).SingleOrDefaultAsync(ct);
        if (wallet == null) return NotFound();
        var ledger = (await db.GiaoDichVis.AsNoTracking().Where(x => x.MaViTien == id).OrderByDescending(x => x.NgayTao).ThenByDescending(x => x.MaGiaoDichVi)
            .Select(x => new LedgerDto(x.MaGiaoDichVi, x.MaViTien, x.SoTien, x.SoDuTruoc, x.SoDuSau, x.LoaiGiaoDich, x.MoTa, x.NgayTao, x.TrangThai)).ToListAsync(ct))
            .Select(x => x with { MoTa = FormatLedgerDescription(x.MoTa) })
            .ToList();
        return Ok(new WalletLedgerDto(wallet, ledger));
    }

    [HttpGet("admin/payments"), Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<List<PaymentDetailDto>>> Payments([FromQuery] decimal? amount, [FromQuery] TrangThaiGiaoDich? status, CancellationToken ct)
    {
        if (amount < 0 || (status.HasValue && !Enum.IsDefined(status.Value))) return BadRequest();
        var query = db.GiaoDichThanhToans.AsNoTracking().AsQueryable();
        if (amount.HasValue) query = query.Where(x => x.SoTien == amount.Value);
        if (status.HasValue) query = query.Where(x => x.TrangThai == status.Value);
        return Ok(await query.OrderByDescending(x => x.NgayTao).ThenByDescending(x => x.MaGiaoDichThanhToan)
            .Select(x => new PaymentDetailDto(x.MaGiaoDichThanhToan, x.MaViTien, x.ViTien!.MaNguoiDung, x.ViTien.NguoiDung!.HoTen, x.MaGiaoDichNgoai, x.PhuongThuc, x.SoTien, x.NgayTao, x.TrangThai)).ToListAsync(ct));
    }

    [HttpGet("transactions/{id:int}")]
    public async Task<ActionResult<LedgerDetailDto>> Transaction(int id, CancellationToken ct)
    {
        var userId = current.GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var entry = await db.GiaoDichVis.AsNoTracking().Where(x => x.MaGiaoDichVi == id && (isAdmin || x.ViTien!.MaNguoiDung == userId))
            .Select(x => new LedgerDto(x.MaGiaoDichVi, x.MaViTien, x.SoTien, x.SoDuTruoc, x.SoDuSau, x.LoaiGiaoDich, x.MoTa, x.NgayTao, x.TrangThai)).SingleOrDefaultAsync(ct);
        if (entry == null) return NotFound();

        var text = entry.MoTa ?? string.Empty;
        var courseId = TagId(text, @"\[KhoaHoc:#(\d+)\]");
        var bookingId = TagId(text, @"\[DatLich:#(\d+)\]");
        var refundId = TagId(text, @"\[YeuCauHuy:#(\d+)\]");
        var payoutId = TagId(text, @"\[LenhRut:#RT-(\d+)\]");
        var key = Regex.Match(text, @"\[Key:([^\]]+)\]").Groups[1].Value;
        if (string.IsNullOrEmpty(key)) key = Regex.Match(text, @"\bVQR[0-9a-zA-Z]+\b").Value;

        PaymentDetailDto? payment = null;
        if (entry.LoaiGiaoDich == LoaiGiaoDichVi.NapTien && !string.IsNullOrEmpty(key))
            payment = await db.GiaoDichThanhToans.AsNoTracking().Where(x => x.MaViTien == entry.MaViTien && x.MaGiaoDichNgoai == key)
                .Select(x => new PaymentDetailDto(x.MaGiaoDichThanhToan, x.MaViTien, x.ViTien!.MaNguoiDung, x.ViTien.NguoiDung!.HoTen, x.MaGiaoDichNgoai, x.PhuongThuc, x.SoTien, x.NgayTao, x.TrangThai)).FirstOrDefaultAsync(ct);
        var course = courseId == null ? null : await db.KhoaHocTriThucs.AsNoTracking().Where(x => x.MaKhoaHoc == courseId)
            .Select(x => new CourseSourceDto(x.MaKhoaHoc, x.TenKhoaHoc, x.GiaTien, x.NgayTao, x.DaPhatHanh)).SingleOrDefaultAsync(ct);
        var booking = bookingId == null ? null : await db.DatLichs.AsNoTracking().Where(x => x.MaDatLich == bookingId)
            .Select(x => new BookingSourceDto(x.MaDatLich, x.GiaTien, x.ThoiGianDat, x.TrangThai)).SingleOrDefaultAsync(ct);
        var refund = refundId == null ? null : await db.YeuCauHuyBuois.AsNoTracking().Where(x => x.MaYeuCauHuy == refundId)
            .Select(x => new RefundSourceDto(x.MaYeuCauHuy, x.MaDatLich, x.SoTienDuocHoan, x.ThoiGianHuy, x.TrangThai)).SingleOrDefaultAsync(ct);
        var payout = payoutId == null ? null : await db.LenhRutTiens.AsNoTracking().Where(x => x.MaLenhRut == payoutId && x.HoSoGiaoVien!.MaNguoiDung == userId || x.MaLenhRut == payoutId && isAdmin)
            .Select(x => new PayoutSourceDto(x.MaLenhRut, x.SoTien, x.NgayYeuCau, x.NgayXuLy, x.TrangThai)).SingleOrDefaultAsync(ct);
        entry = entry with { MoTa = FormatLedgerDescription(entry.MoTa) };
        return Ok(new LedgerDetailDto(entry, payment, course, booking, refund, payout));
    }

    private static string? FormatLedgerDescription(string? moTa)
    {
        if (string.IsNullOrWhiteSpace(moTa)) return moTa;
        var premiumMatch = Regex.Match(moTa.Trim(), @"^PREMIUM:[^:\s]+:(\d+)$", RegexOptions.IgnoreCase);
        return premiumMatch.Success ? $"Thanh toán gói Premium #{premiumMatch.Groups[1].Value}" : moTa;
    }

    private static int? TagId(string text, string pattern)
    {
        var match = Regex.Match(text, pattern);
        return match.Success && int.TryParse(match.Groups[1].Value, out var id) ? id : null;
    }
}
