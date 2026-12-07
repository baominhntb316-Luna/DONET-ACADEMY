namespace DONET_Academy.Core.Contracts;

// TV2 — API quản trị học thuật (Admin): khối lớp, môn học, tổ hợp, khóa học/chương/bài, học viên, lượt AI.
// Request dùng kiểu nullable và được kiểm tra trong service để trả thông báo tiếng Việt
// (không để [ApiController] tự trả lỗi tiếng Anh).

public sealed record AdminGradeDto(int MaKhoiLop, string TenKhoi, int ThuTu, int SoMonHoc, int SoHocSinh, int SoKhoaHoc);
public sealed record SaveGradeRequest(string? TenKhoi, int ThuTu);

public sealed record AdminSubjectDto(
    int MaMonHoc, string TenMonHoc, string? NhomMon, string? MoTa, int? MaKhoiLop, string? TenKhoi, string? IconName,
    bool TrangThai, int SoToHop, int SoKhoaHoc, int SoGiaoVien);
public sealed record SaveSubjectRequest(string? TenMonHoc, string? NhomMon, string? MoTa, int? MaKhoiLop, string? IconName);
public sealed record SetStatusRequest(bool TrangThai);

public sealed record AdminCombinationDto(
    int MaToHopMon, string TenToHop, string? MoTa, string Loai, bool TrangThai, List<SubjectDto> MonHocs,
    int? MaNguoiTao, string? TenNguoiTao, string? EmailNguoiTao, int SoHocSinhChon, int SoHocSinhChonLamChinh);
public sealed record SaveDefaultCombinationRequest(string? TenToHop, string? MoTa, List<int>? MaMonHocs);
public sealed record AdminCombinationStudentDto(int MaHoSoHocSinh, string HoTen, string Email, DateTime NgayChon, bool LaToHopChinh);

public sealed record AdminCourseListItemDto(
    int MaKhoaHoc, string TenKhoaHoc, string TenMonHoc, string? TenKhoi, decimal GiaTien, bool DaPhatHanh,
    DateTime NgayTao, int SoChuong, int SoBaiHoc, int SoHocVien, decimal DoanhThu);
public sealed record AdminLessonDto(
    int MaBaiHoc, int MaChuongHoc, string TieuDe, string? VideoUrl, string? NoiDung, int ThoiLuongPhut, int ThuTu,
    bool MienPhiXemTruoc, int SoHocSinhDaHoc);
public sealed record AdminChapterDto(int MaChuongHoc, string TenChuong, int ThuTu, List<AdminLessonDto> BaiHocs);
public sealed record AdminCourseDetailDto(
    int MaKhoaHoc, string TenKhoaHoc, string? MoTa, int MaMonHoc, int? MaKhoiLop, decimal GiaTien, string? HinhAnh,
    bool DaPhatHanh, DateTime NgayTao, int SoHocVien, List<AdminChapterDto> Chuongs);
public sealed record SaveCourseRequest(string? TenKhoaHoc, string? MoTa, int MaMonHoc, int? MaKhoiLop, decimal GiaTien, string? HinhAnh);
public sealed record SetPublishRequest(bool DaPhatHanh);
public sealed record SaveChapterRequest(string? TenChuong, int? ThuTu);
public sealed record SaveLessonRequest(string? TieuDe, string? VideoUrl, string? NoiDung, int ThoiLuongPhut, int? ThuTu, bool MienPhiXemTruoc);

public sealed record AdminEnrollmentDto(
    int MaDangKy, int MaHoSoHocSinh, string HoTen, string Email, decimal GiaChot, DateTime NgayMua, bool TrangThai,
    int SoBaiDaHoanThanh, int TongSoBai, int PhanTram, DateTime? LanHocCuoi);
public sealed record AdminCourseEnrollmentsDto(
    int MaKhoaHoc, string TenKhoaHoc, decimal GiaHienTai, int TongSoBai, decimal TongDoanhThu, List<AdminEnrollmentDto> HocViens);

public sealed record AdminAiUsageDto(
    int MaHoSoHocSinh, string HoTen, string Email, DateTime Ngay, int SoLuotDaDung, int SoLuotToiDaNgay, bool LaPremium);
public sealed record AdminAiUsagePageDto(DateTime TuNgay, DateTime DenNgay, int TongLuot, int SoHocSinh, List<AdminAiUsageDto> Dong);
