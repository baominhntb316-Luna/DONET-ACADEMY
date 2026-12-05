using System.ComponentModel.DataAnnotations;

namespace DONET_Academy.Core.Contracts;

// ========================================================
// TV2 — HỢP ĐỒNG DTO HỌC THUẬT: TỔ HỢP MÔN, KHÓA HỌC TRI THỨC, TIẾN ĐỘ & AI TUTOR
// ========================================================

public sealed record Tv2ServiceResult<T>(bool Success, T? Data, string Message, int StatusCode = 200)
{
    public static Tv2ServiceResult<T> Ok(T data, string message = "", int statusCode = 200) => new(true, data, message, statusCode);
    public static Tv2ServiceResult<T> Fail(string message, int statusCode = 400) => new(false, default, message, statusCode);
}

public static class Tv2Rules
{
    /// <summary>Tổ hợp tự tạo phải có đúng 3 môn (giống tổ hợp xét tuyển).</summary>
    public const int SoMonToHopTuTao = 3;
    /// <summary>Số tổ hợp tự tạo tối đa mỗi học sinh.</summary>
    public const int SoToHopTuTaoToiDa = 5;
    public const int DoDaiCauHoiAiToiDa = 1000;

    /// <summary>Loại nhiệm vụ ngày (NhiemVuNgay.Condition) mà TV2 báo tiến độ cho TV3. Phải khớp hằng số bên MissionProgressService.</summary>
    public const string NhiemVuHocBai = "lesson";

    public const int DoDaiTenToHopToiThieu = 2;
    public const int DoDaiTenToHopToiDa = 50;
    public const int DoDaiMoTaToHopToiDa = 250;

    /// <summary>Kiểm tra tên/mô tả tổ hợp tự tạo (dùng ở Web BFF để báo lỗi tiếng Việt trước khi gọi API). Trả null nếu hợp lệ.</summary>
    public static string? KiemTraThongTinToHop(string? tenToHop, string? moTa)
    {
        var ten = tenToHop?.Trim() ?? "";
        if (ten.Length == 0) return "Vui lòng nhập tên tổ hợp.";
        if (ten.Length < DoDaiTenToHopToiThieu || ten.Length > DoDaiTenToHopToiDa)
            return $"Tên tổ hợp phải dài từ {DoDaiTenToHopToiThieu} đến {DoDaiTenToHopToiDa} ký tự.";
        if ((moTa?.Trim().Length ?? 0) > DoDaiMoTaToHopToiDa)
            return $"Mô tả tối đa {DoDaiMoTaToHopToiDa} ký tự.";
        return null;
    }
    public const string NhiemVuHoiAi = "ai";
}

// --- Module 3.3: Khối lớp, Môn học & Tổ hợp ---
public sealed record SubjectDto(int MaMonHoc, string TenMonHoc, string? NhomMon, string? IconName);

public sealed record CombinationDto(
    int MaToHopMon,
    string TenToHop,
    string? MoTa,
    string Loai,
    bool LaCuaToi,
    bool DaChon,
    bool LaToHopChinh,
    List<SubjectDto> MonHocs);

public sealed record MyCombinationsPageDto(
    List<CombinationDto> ToHops,
    List<SubjectDto> MonHocCoTheChon,
    int SoMonToHopTuTao,
    int SoToHopTuTaoToiDa);

public sealed record SaveCustomCombinationRequest(
    [Required(ErrorMessage = "Vui lòng nhập tên tổ hợp."),
     StringLength(Tv2Rules.DoDaiTenToHopToiDa, MinimumLength = Tv2Rules.DoDaiTenToHopToiThieu, ErrorMessage = "Tên tổ hợp phải dài từ 2 đến 50 ký tự.")] string TenToHop,
    [StringLength(Tv2Rules.DoDaiMoTaToHopToiDa, ErrorMessage = "Mô tả tối đa 250 ký tự.")] string? MoTa,
    [Required(ErrorMessage = "Vui lòng chọn môn học.")] List<int> MaMonHocs);

// --- Module 3.4: Khóa học tri thức, Chương/Bài & Tiến độ ---
public sealed record CourseListItemDto(
    int MaKhoaHoc,
    string TenKhoaHoc,
    string? MoTa,
    int MaMonHoc,
    string TenMonHoc,
    int? MaKhoiLop,
    string? TenKhoi,
    decimal GiaTien,
    string? HinhAnh,
    int SoChuong,
    int SoBaiHoc,
    int TongThoiLuongPhut,
    bool DaDangKy,
    int PhanTramHoanThanh,
    bool DaYeuThich = false);

public sealed record CourseCatalogDto(
    List<CourseListItemDto> KhoaHocs,
    List<SubjectDto> MonHocs,
    List<LookupDto> KhoiLops,
    int? MaKhoiLopCuaToi,
    int? MaMonHocDangLoc,
    int? MaKhoiLopDangLoc,
    bool ChiKhoaCuaToi,
    bool ChiYeuThich = false);

public sealed record LessonOutlineDto(
    int MaBaiHoc,
    string TieuDe,
    int ThoiLuongPhut,
    int ThuTu,
    bool MienPhiXemTruoc,
    bool CoTheXem,
    bool DaHoanThanh);

public sealed record ChapterDto(int MaChuongHoc, string TenChuong, int ThuTu, List<LessonOutlineDto> BaiHocs);

public sealed record CourseDetailDto(
    int MaKhoaHoc,
    string TenKhoaHoc,
    string? MoTa,
    string TenMonHoc,
    string? TenKhoi,
    decimal GiaTien,
    string? HinhAnh,
    bool DaPhatHanh,
    bool DaDangKy,
    decimal? GiaDaThanhToan,
    int SoBaiDaHoanThanh,
    int TongSoBai,
    int PhanTramHoanThanh,
    int TongThoiLuongPhut,
    List<ChapterDto> Chuongs,
    bool DaYeuThich = false);

public sealed record CourseFavoriteResultDto(int MaKhoaHoc, bool DaYeuThich);

public sealed record LessonDto(
    int MaBaiHoc,
    string TieuDe,
    string? VideoUrl,
    string? NoiDung,
    int ThoiLuongPhut,
    bool MienPhiXemTruoc,
    bool DaDangKy,
    bool DaHoanThanh,
    int MaKhoaHoc,
    string TenKhoaHoc,
    string TenChuong,
    int? MaBaiTruoc,
    int? MaBaiSau,
    int PhanTramHoanThanh,
    List<ChapterDto> Chuongs);

public sealed record PurchaseCourseResultDto(
    int MaDangKy,
    int MaKhoaHoc,
    string TenKhoaHoc,
    decimal SoTienThanhToan,
    decimal? SoDuConLai);

public sealed record CompleteLessonRequest(
    [Range(0, 86400, ErrorMessage = "Thời gian học không hợp lệ.")] int? ThoiGianHocGiay);

public sealed record LessonProgressDto(
    int MaBaiHoc,
    bool DaHoanThanh,
    int SoBaiDaHoanThanh,
    int TongSoBai,
    int PhanTramHoanThanh);

// --- Module 3.19: AI Tutor & Quota ngày ---
public sealed record AiQuotaDto(
    int SoLuotDaDung,
    int SoLuotToiDaNgay,
    int SoLuotConLai,
    bool LaPremium,
    DateTime NgayApDung);

public sealed record AskAiTutorRequest(
    [Required(ErrorMessage = "Vui lòng nhập câu hỏi."),
     StringLength(Tv2Rules.DoDaiCauHoiAiToiDa, MinimumLength = 2, ErrorMessage = "Câu hỏi phải dài từ 2 đến 1000 ký tự.")] string CauHoi,
    [StringLength(100, ErrorMessage = "Tên môn học quá dài.")] string? MonHoc);

public sealed record AiTutorAnswerDto(
    string TraLoi,
    bool LaTraLoiDuPhong,
    AiQuotaDto Quota);
