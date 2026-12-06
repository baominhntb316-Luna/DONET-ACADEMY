using DONET_Academy.Core.Entities;

namespace DONET_Academy.Core.Interfaces
{
    public sealed class TeacherRevenueSummaryDto
    {
        public int MaHoSoGiaoVien { get; init; }
        public int Thang { get; init; }
        public int Nam { get; init; }
        public decimal TongThuNhapThang { get; init; }
        public int SoBuoiDayThang { get; init; }
        public decimal SoDuCoTheRut { get; init; }
        public decimal TongDaRutThanhCong { get; init; }
        public decimal TongChoDuyetRut { get; init; }
        public double TiLeSanHienTai { get; init; }
        public List<BaoCaoDoanhThuGiaoVien> LichSuBaoCao { get; init; } = new();
    }

    public sealed record DailyRevenueDto(
        DateTime Ngay,
        decimal TongNapTien,
        decimal TongPhiNenTang,
        decimal TongHoanTien,
        decimal TongChiTraGiaoVien,
        decimal TongDoanhThuQuyetToan = 0,
        decimal TongThuNhapGiaoVien = 0);

    public sealed class AdminRevenueSummaryDto
    {
        public int Thang { get; init; }
        public int Nam { get; init; }
        public decimal TongNapTien { get; init; }
        public decimal TongDoanhThuQuyetToan { get; init; }
        public decimal TongPhiNenTang { get; init; }
        public decimal TongThuNhapGiaoVien { get; init; }
        public decimal TongChiTraGiaoVien { get; init; }
        public decimal TongHoanTien { get; init; }
        public double TiLeSanHienTai { get; init; } = 0.20;
        public int SoLenhRutChoDuyet { get; init; }
        public decimal TongTienChoDuyetRut { get; init; }
        public List<BaoCaoDoanhThuAdmin> LichSuBaoCao { get; init; } = new();
        public List<DailyRevenueDto> BaoCaoTheoNgay { get; init; } = new();
    }

    public interface IRevenueReportService
    {
        Task<TeacherRevenueSummaryDto> GetTeacherRevenueSummaryAsync(int maHoSoGiaoVien, int? thang = null, int? nam = null, CancellationToken ct = default);
        Task<AdminRevenueSummaryDto> GetAdminRevenueSummaryAsync(int? thang = null, int? nam = null, CancellationToken ct = default);
    }
}
