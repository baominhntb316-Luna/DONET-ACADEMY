using System;
using System.Collections.Generic;

namespace DONET_Academy.Core.Contracts;

public sealed record WalletBalanceMiniDto(
    decimal SoDuKhaDung,
    decimal SoDuDongBang);

public sealed record DashboardCourseSummaryDto(
    int MaKhoaHoc,
    string TenKhoaHoc,
    string TenMonHoc,
    decimal GiaTien,
    bool DaDangKy,
    int TongSoBai,
    int SoBaiHoanThanh,
    int PhanTramHoanThanh);

public sealed record DashboardMissionSummaryDto(
    int MaNhiemVuNgay,
    string TenNhiemVu,
    int TienDoHienTai,
    int SoLuongYeuCau,
    int PhanThuongXP,
    bool DaHoanThanh,
    bool DaNhanThuong);

public sealed record DashboardSessionSummaryDto(
    int MaPhienHoc,
    int MaDatLich,
    string TenMonHoc,
    string TenDoiTac,
    DateTime ThoiGianBatDau,
    DateTime ThoiGianKetThuc,
    string MaPhong,
    string? LinkPhongHoc,
    string TrangThai,
    decimal GiaTien);

public sealed record StudentDashboardDto(
    string HoTen,
    string TenKhoiLop,
    int DiemXP,
    string TenCapDo,
    bool LaPremium,
    DateTime? NgayHetHanPremium,
    decimal SoDuKhaDung,
    decimal SoDuDongBang,
    int AiLuotDaDung,
    int AiLuotToiDa,
    List<DashboardCourseSummaryDto> KhoaHocCuaToi,
    List<DashboardMissionSummaryDto> NhiemVuHomNay,
    List<DashboardSessionSummaryDto> BuoiHocSapToi);

public sealed record TeacherDashboardDto(
    string HoTen,
    string? GioiThieu,
    string? BangCap,
    double DanhGiaTB,
    int SoLuotDanhGia,
    string TrangThaiDuyet,
    decimal SoDuKhaDung,
    decimal DoanhThuThangNay,
    int SoBuoiDayThangNay,
    double TiLeSanNhan,
    int SoLichRanhTrong,
    List<string> MonHocDaDuyet,
    List<DashboardSessionSummaryDto> BuoiDaySapToi);
