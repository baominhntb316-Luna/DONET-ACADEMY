using System.ComponentModel.DataAnnotations;

namespace DONET_Academy.Core.Contracts;

// ========================================================
// TV2 — HỢP ĐỒNG DTO HỌC THUẬT: TỔ HỢP MÔN, KHÓA HỌC TRI THỨC, TIẾN ĐỘ & AI TUTOR
// ========================================================

public sealed record ServiceResult<T>(bool Success, T? Data, string Message, int StatusCode = 200)
{
    public static ServiceResult<T> Ok(T data, string message = "", int statusCode = 200) => new(true, data, message, statusCode);
    public static ServiceResult<T> Fail(string message, int statusCode = 400) => new(false, default, message, statusCode);
}

public static class AcademicRules
{
    /// <summary>Tổ hợp tự tạo phải có đúng 3 môn (giống tổ hợp xét tuyển).</summary>
    public const int SoMonToHopTuTao = 3;
    /// <summary>Số tổ hợp tự tạo tối đa mỗi học sinh.</summary>
    public const int SoToHopTuTaoToiDa = 5;
    public const int DoDaiCauHoiAiToiDa = 1000;

    /// <summary>AI Tutor nhớ tối đa bấy nhiêu lượt hỏi–đáp gần nhất trong cùng cuộc trò chuyện (mỗi lượt = 1 câu hỏi + 1 câu trả lời).</summary>
    public const int SoLuotNhoAiToiDa = 6;

    /// <summary>Độ dài tối đa của mỗi tin nhắn cũ gửi lại cho AI (cắt bớt phần dư để tiết kiệm token).</summary>
    public const int DoDaiTinNhanNhoToiDa = 2000;

    /// <summary>Số ảnh tối đa trong một tin nhắn gửi AI Tutor (vẫn tính 1 lượt).</summary>
    public const int SoAnhAiToiDa = 3;

    /// <summary>Dung lượng tối đa mỗi ảnh sau khi giải mã (trình duyệt đã thu nhỏ trước khi gửi).</summary>
    public const int KichThuocAnhAiToiDaByte = 4 * 1024 * 1024;

    /// <summary>Loại nhiệm vụ ngày (NhiemVuNgay.Condition) mà TV2 báo tiến độ cho TV3. Phải khớp hằng số bên MissionProgressService.</summary>
    public const string NhiemVuHocBai = "lesson";

    /// <summary>
    /// Thời gian tối thiểu (giây) phải ở trong bài, tính từ lúc mở bài, mới được đánh dấu hoàn thành:
    /// một nửa thời lượng bài, không dưới 20 giây và không quá <paramref name="toiDaGiay"/> (mặc định 2 phút).
    /// Chặn bấm "hoàn thành" liền tay để lấy tiến độ/XP. toiDaGiay = 0 → tắt luật (dùng cho CI/kiểm thử tự động).
    /// </summary>
    public static int ThoiGianHocToiThieuGiay(int thoiLuongPhut, int toiDaGiay = 120) =>
        toiDaGiay <= 0 ? 0 : Math.Clamp(thoiLuongPhut * 30, Math.Min(20, toiDaGiay), toiDaGiay);

    /// <summary>Mở lại bài sau khoảng này (chưa hoàn thành) thì tính lại thời gian học từ đầu.</summary>
    public static readonly TimeSpan HieuLucLanMoBai = TimeSpan.FromHours(6);

    /// <summary>Độ dài tối đa phần nội dung bài học gửi kèm cho AI Tutor khi hỏi về bài đó.</summary>
    public const int DoDaiNoiDungBaiChoAiToiDa = 1500;

    public const int DoDaiTuKhoaTimKhoaHocToiDa = 100;

    /// <summary>Thông báo khi học sinh hỏi AI Tutor lúc đang có lượt thi tính giờ chưa nộp (chống gian lận, phối hợp TV3).</summary>
    public const string AiKhoaKhiDangThi =
        "Bạn đang làm bài thi tính giờ. AI Tutor tạm khóa đến khi bạn nộp bài hoặc hết giờ làm bài.";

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
     StringLength(AcademicRules.DoDaiTenToHopToiDa, MinimumLength = AcademicRules.DoDaiTenToHopToiThieu, ErrorMessage = "Tên tổ hợp phải dài từ 2 đến 50 ký tự.")] string TenToHop,
    [StringLength(AcademicRules.DoDaiMoTaToHopToiDa, ErrorMessage = "Mô tả tối đa 250 ký tự.")] string? MoTa,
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
    bool ChiYeuThich = false,
    List<CatalogCombinationDto>? ToHopCuaToi = null,
    int? MaToHopDangLoc = null,
    string? TuKhoa = null,
    string? SapXep = null);

/// <summary>Tổ hợp học sinh đã chọn — dùng để gợi ý và lọc khóa học theo các môn trong tổ hợp.</summary>
public sealed record CatalogCombinationDto(int MaToHopMon, string TenToHop, bool LaToHopChinh, List<SubjectDto> MonHocs);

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
    List<ChapterDto> Chuongs,
    int GiayConLaiDeHoanThanh = 0,
    string? TenMonHoc = null);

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
    DateTime NgayApDung,
    bool DangLamBaiThi = false);

/// <summary>
/// Câu hỏi gửi AI Tutor. Có thể chỉ gửi ảnh (đề bài / bài làm) mà không gõ chữ; khi không có ảnh thì câu hỏi phải từ 2 ký tự.
/// Mỗi tin nhắn (dù kèm 0–3 ảnh) tính 1 lượt trong QuotaAI.
/// </summary>
public sealed record AskAiTutorRequest(
    [StringLength(AcademicRules.DoDaiCauHoiAiToiDa, ErrorMessage = "Câu hỏi tối đa 1000 ký tự.")] string? CauHoi,
    [StringLength(100, ErrorMessage = "Tên môn học quá dài.")] string? MonHoc,
    List<AiChatTurnDto>? LichSu = null,
    [MaxLength(AcademicRules.SoAnhAiToiDa, ErrorMessage = "Mỗi tin nhắn gửi tối đa 3 ảnh.")] List<AiImageDto>? HinhAnh = null,
    int? MaBaiHoc = null);

/// <summary>Bài học đang được hỏi trong AI Tutor (nút "Hỏi AI về bài này" ở trang học).</summary>
public sealed record AiLessonContextDto(int MaBaiHoc, string TieuDe, int MaKhoaHoc, string TenKhoaHoc, string MonHoc);

/// <summary>Ảnh đính kèm câu hỏi AI: MimeType (image/jpeg, image/png, image/webp) + dữ liệu base64 (không kèm tiền tố data:).</summary>
public sealed record AiImageDto(string? MimeType, string? DuLieuBase64);

/// <summary>
/// Một tin nhắn trước đó trong cuộc trò chuyện AI (do trình duyệt gửi kèm để AI nhớ ngữ cảnh).
/// VaiTro: "user" (học sinh) hoặc "model" (AI). Server tự cắt bớt và lọc, không tin tuyệt đối dữ liệu này.
/// </summary>
public sealed record AiChatTurnDto(string? VaiTro, string? NoiDung);

/// <param name="MonHoc">Môn AI xác định cho câu hỏi (khớp danh sách môn đang hoạt động); null nếu không xác định được.
/// Web dùng để tự chuyển môn khi học sinh chọn nhầm.</param>
public sealed record AiTutorAnswerDto(
    string TraLoi,
    bool LaTraLoiDuPhong,
    AiQuotaDto Quota,
    string? MonHoc = null);
