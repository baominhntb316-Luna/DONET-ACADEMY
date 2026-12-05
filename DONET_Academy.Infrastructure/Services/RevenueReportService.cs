using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Services
{
    public class RevenueReportService : IRevenueReportService
    {
        private readonly ApplicationDbContext _db;

        public RevenueReportService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<TeacherRevenueSummaryDto> GetTeacherRevenueSummaryAsync(
            int maHoSoGiaoVien,
            int? thang = null,
            int? nam = null,
            CancellationToken ct = default)
        {
            var now = DateTime.UtcNow.AddHours(7);
            int targetMonth = thang ?? now.Month;
            int targetYear = nam ?? now.Year;

            var monthStartUtc = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc).AddHours(-7);
            var monthEndUtc = monthStartUtc.AddMonths(1);

            var teacher = await _db.HoSoGiaoViens.FirstOrDefaultAsync(g => g.MaHoSoGiaoVien == maHoSoGiaoVien, ct);
            var wallet = teacher != null
                ? await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == teacher.MaNguoiDung, ct)
                : null;

            var teacherSlotIds = await _db.LichRanhGiaoViens
                .Where(l => l.MaHoSoGiaoVien == maHoSoGiaoVien)
                .Select(l => l.MaLichRanh)
                .ToListAsync(ct);

            var teacherDatLichIds = await _db.DatLichs
                .Where(d => teacherSlotIds.Contains(d.MaLichRanh))
                .Select(d => d.MaDatLich)
                .ToListAsync(ct);

            var teacherEscrowIds = await _db.KhoanTamGius
                .Where(k => teacherDatLichIds.Contains(k.MaDatLich))
                .Select(k => k.MaKhoanTamGiu)
                .ToListAsync(ct);

            var splitsInMonth = await _db.PhanChiaDoanhThus
                .Where(p => teacherEscrowIds.Contains(p.MaKhoanTamGiu)
                            && p.NgayQuyetToan >= monthStartUtc
                            && p.NgayQuyetToan < monthEndUtc)
                .ToListAsync(ct);

            var history = await _db.BaoCaoDoanhThuGiaoViens
                .Where(b => b.MaHoSoGiaoVien == maHoSoGiaoVien)
                .OrderByDescending(b => b.Nam)
                .ThenByDescending(b => b.Thang)
                .ToListAsync(ct);

            var payouts = await _db.LenhRutTiens
                .Where(l => l.MaHoSoGiaoVien == maHoSoGiaoVien)
                .ToListAsync(ct);

            var activePolicy = await _db.ChinhSachHoaHongs
                .Where(c => c.HieuLuc)
                .OrderByDescending(c => c.NgayApDung)
                .FirstOrDefaultAsync(ct);

            decimal liveMonthIncome = splitsInMonth.Sum(s => s.TienGiaoVienNhan);
            int liveMonthSessions = splitsInMonth.Count;

            // Nếu tháng mục tiêu chưa có dữ liệu quyết toán live nhưng có bản ghi BaoCaoDoanhThuGiaoVien (từ seed)
            var matchedHistory = history.FirstOrDefault(h => h.Thang == targetMonth && h.Nam == targetYear);
            if (liveMonthIncome == 0 && matchedHistory != null)
            {
                liveMonthIncome = matchedHistory.TongThuNhap;
                liveMonthSessions = matchedHistory.SoBuoiDay;
            }

            return new TeacherRevenueSummaryDto
            {
                MaHoSoGiaoVien = maHoSoGiaoVien,
                Thang = targetMonth,
                Nam = targetYear,
                TongThuNhapThang = liveMonthIncome,
                SoBuoiDayThang = liveMonthSessions,
                SoDuCoTheRut = wallet?.SoDuKhaDung ?? 0,
                TongDaRutThanhCong = payouts.Where(p => p.TrangThai == TrangThaiLenhRut.DaChuyenTien).Sum(p => p.SoTien),
                TongChoDuyetRut = payouts.Where(p => p.TrangThai == TrangThaiLenhRut.ChoDuyet).Sum(p => p.SoTien),
                TiLeSanHienTai = activePolicy?.TiLeSanNhan ?? 0.20,
                LichSuBaoCao = history
            };
        }

        public async Task<AdminRevenueSummaryDto> GetAdminRevenueSummaryAsync(
            int? thang = null,
            int? nam = null,
            CancellationToken ct = default)
        {
            var now = DateTime.UtcNow.AddHours(7);
            int targetMonth = thang ?? now.Month;
            int targetYear = nam ?? now.Year;

            var monthStartUtc = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc).AddHours(-7);
            var monthEndUtc = monthStartUtc.AddMonths(1);

            var ledgersInMonth = await _db.GiaoDichVis
                .Where(g => g.TrangThai == TrangThaiGiaoDich.ThanhCong
                            && g.NgayTao >= monthStartUtc
                            && g.NgayTao < monthEndUtc)
                .ToListAsync(ct);

            var splitsInMonth = await _db.PhanChiaDoanhThus
                .Where(p => p.NgayQuyetToan >= monthStartUtc && p.NgayQuyetToan < monthEndUtc)
                .ToListAsync(ct);

            var pendingPayouts = await _db.LenhRutTiens
                .Where(l => l.TrangThai == TrangThaiLenhRut.ChoDuyet)
                .ToListAsync(ct);

            var history = await _db.BaoCaoDoanhThuAdmins
                .OrderByDescending(b => b.Nam)
                .ThenByDescending(b => b.Thang)
                .ToListAsync(ct);

            var courseAndPremiumRevenue = ledgersInMonth
                .Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.ThanhToanKhoaHoc || g.LoaiGiaoDich == LoaiGiaoDichVi.ThanhToanPremium)
                .Sum(g => Math.Abs(g.SoTien));

            return new AdminRevenueSummaryDto
            {
                Thang = targetMonth,
                Nam = targetYear,
                TongNapTien = ledgersInMonth.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.NapTien).Sum(g => Math.Abs(g.SoTien)),
                TongDoanhThuQuyetToan = splitsInMonth.Sum(s => s.TongTien) + courseAndPremiumRevenue,
                TongPhiNenTang = splitsInMonth.Sum(s => s.TienSanNhan) + courseAndPremiumRevenue,
                TongChiTraGiaoVien = splitsInMonth.Sum(s => s.TienGiaoVienNhan),
                TongHoanTien = ledgersInMonth.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.HoanTienHuyLich).Sum(g => Math.Abs(g.SoTien)),
                SoLenhRutChoDuyet = pendingPayouts.Count,
                TongTienChoDuyetRut = pendingPayouts.Sum(p => p.SoTien),
                LichSuBaoCao = history
            };
        }
    }
}
