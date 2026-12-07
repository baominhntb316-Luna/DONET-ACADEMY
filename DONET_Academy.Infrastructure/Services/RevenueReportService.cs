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
            if (targetMonth is < 1 or > 12 || targetYear is < 1 or > 9998)
                throw new ArgumentOutOfRangeException(nameof(thang), "Tháng phải từ 1 đến 12; năm phải từ 1 đến 9998.");

            var localStart = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthStartUtc = localStart == DateTime.MinValue ? DateTime.MinValue : localStart.AddHours(-7);
            var monthEndUtc = localStart.AddMonths(1).AddHours(-7);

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
                .Include(p => p.KhoanTamGiu)
                .ThenInclude(k => k!.DatLich)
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

            var nowUtc = DateTime.UtcNow;
            var activePolicy = await _db.ChinhSachHoaHongs
                .Where(c => c.HieuLuc && c.NgayApDung <= nowUtc && (c.HieuLucDen == null || c.HieuLucDen > nowUtc))
                .OrderByDescending(c => c.NgayApDung)
                .ThenByDescending(c => c.MaChinhSachHoaHong)
                .FirstOrDefaultAsync(ct);

            decimal liveMonthIncome = splitsInMonth.Sum(s => s.TienGiaoVienNhan);
            int liveMonthSessions = splitsInMonth.Count(s => s.KhoanTamGiu?.DatLich == null || s.KhoanTamGiu.DatLich.TrangThai == TrangThaiDatLich.HoanThanh);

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
                SoDuCoTheRut = Math.Max(0, (wallet?.SoDuKhaDung ?? 0) - payouts.Where(p => p.TrangThai == TrangThaiLenhRut.ChoDuyet).Sum(p => p.SoTien)),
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
            if (targetMonth is < 1 or > 12 || targetYear is < 1 or > 9998)
                throw new ArgumentOutOfRangeException(nameof(thang), "Tháng phải từ 1 đến 12; năm phải từ 1 đến 9998.");

            var localStart = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthStartUtc = localStart == DateTime.MinValue ? DateTime.MinValue : localStart.AddHours(-7);
            var monthEndUtc = localStart.AddMonths(1).AddHours(-7);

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

            var nowUtc = DateTime.UtcNow;
            var activePolicy = await _db.ChinhSachHoaHongs
                .Where(c => c.HieuLuc && c.NgayApDung <= nowUtc && (c.HieuLucDen == null || c.HieuLucDen > nowUtc))
                .OrderByDescending(c => c.NgayApDung)
                .ThenByDescending(c => c.MaChinhSachHoaHong)
                .FirstOrDefaultAsync(ct);

            var courseAndPremiumRevenue = ledgersInMonth
                .Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.ThanhToanKhoaHoc || g.LoaiGiaoDich == LoaiGiaoDichVi.ThanhToanPremium)
                .Sum(g => Math.Abs(g.SoTien));

            var daily = Enumerable.Range(1, DateTime.DaysInMonth(targetYear, targetMonth)).Select(day =>
            {
                var date = new DateTime(targetYear, targetMonth, day);
                var entries = ledgersInMonth.Where(g => g.NgayTao.AddHours(7).Date == date).ToList();
                var splits = splitsInMonth.Where(s => s.NgayQuyetToan.AddHours(7).Date == date).ToList();
                var sales = entries.Where(g => g.LoaiGiaoDich is LoaiGiaoDichVi.ThanhToanKhoaHoc or LoaiGiaoDichVi.ThanhToanPremium).Sum(g => Math.Abs(g.SoTien));
                return new DailyRevenueDto(date,
                    entries.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.NapTien).Sum(g => Math.Abs(g.SoTien)),
                    splits.Sum(s => s.TienSanNhan) + sales,
                    entries.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.HoanTienHuyLich).Sum(g => Math.Abs(g.SoTien)),
                    entries.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.RutTien).Sum(g => Math.Abs(g.SoTien)),
                    splits.Sum(s => s.TongTien) + sales,
                    splits.Sum(s => s.TienGiaoVienNhan));
            }).ToList();

            return new AdminRevenueSummaryDto
            {
                Thang = targetMonth,
                Nam = targetYear,
                TongNapTien = ledgersInMonth.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.NapTien).Sum(g => Math.Abs(g.SoTien)),
                TongDoanhThuQuyetToan = splitsInMonth.Sum(s => s.TongTien) + courseAndPremiumRevenue,
                TongPhiNenTang = splitsInMonth.Sum(s => s.TienSanNhan) + courseAndPremiumRevenue,
                TongThuNhapGiaoVien = splitsInMonth.Sum(s => s.TienGiaoVienNhan),
                TongChiTraGiaoVien = ledgersInMonth.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.RutTien).Sum(g => Math.Abs(g.SoTien)),
                TongHoanTien = ledgersInMonth.Where(g => g.LoaiGiaoDich == LoaiGiaoDichVi.HoanTienHuyLich).Sum(g => Math.Abs(g.SoTien)),
                TiLeSanHienTai = activePolicy?.TiLeSanNhan ?? 0.20,
                SoLenhRutChoDuyet = pendingPayouts.Count,
                TongTienChoDuyetRut = pendingPayouts.Sum(p => p.SoTien),
                BaoCaoTheoNgay = daily,
                LichSuBaoCao = history
            };
        }
    }
}
