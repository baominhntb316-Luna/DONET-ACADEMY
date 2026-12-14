using DONET_Academy.Core.Contracts;

namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// TV2 — Tổ hợp môn: chọn tổ hợp mặc định, tự tạo tổ hợp (TU_TAO), đánh dấu duy nhất 1 tổ hợp chính.
/// UML: ToHopHocTap.themMon(), ToHopHocTap.xoaMon(), HoSoHocSinh.chonToHop().
/// </summary>
public interface ICombinationService
{
    Task<MyCombinationsPageDto> GetMyCombinationsAsync(int maHoSoHocSinh, int maNguoiDung, CancellationToken ct = default);
    Task<Tv2ServiceResult<CombinationDto>> SelectAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, CancellationToken ct = default);
    Task<Tv2ServiceResult<bool>> UnselectAsync(int maHoSoHocSinh, int maToHopMon, CancellationToken ct = default);
    Task<Tv2ServiceResult<bool>> SetPrimaryAsync(int maHoSoHocSinh, int maToHopMon, CancellationToken ct = default);
    Task<Tv2ServiceResult<CombinationDto>> CreateCustomAsync(int maHoSoHocSinh, int maNguoiDung, SaveCustomCombinationRequest request, CancellationToken ct = default);
    Task<Tv2ServiceResult<CombinationDto>> UpdateCustomAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, SaveCustomCombinationRequest request, CancellationToken ct = default);
    Task<Tv2ServiceResult<bool>> DeleteCustomAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, CancellationToken ct = default);
}

/// <summary>
/// TV2 — Khóa học tri thức: danh sách, chi tiết, mua (chốt giá + trừ ví TV5), vào học (kiểm tra quyền), tiến độ.
/// UML: DangKyKhoaHoc.dangKy().
/// </summary>
public interface ICourseService
{
    Task<CourseCatalogDto> GetCatalogAsync(int maHoSoHocSinh, int? maMonHoc, int? maKhoiLop, bool chiKhoaCuaToi, bool chiYeuThich = false, int? maToHop = null, string? tuKhoa = null, string? sapXep = null, CancellationToken ct = default);
    Task<Tv2ServiceResult<CourseDetailDto>> GetDetailAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct = default);
    /// <param name="giaMongDoi">Giá học sinh thấy khi bấm mua; khác giá hiện tại thì từ chối (Admin vừa đổi giá).</param>
    Task<Tv2ServiceResult<PurchaseCourseResultDto>> PurchaseAsync(int maHoSoHocSinh, int maKhoaHoc, decimal? giaMongDoi = null, CancellationToken ct = default);
    Task<Tv2ServiceResult<LessonDto>> GetLessonAsync(int maHoSoHocSinh, int maBaiHoc, CancellationToken ct = default);
    Task<Tv2ServiceResult<LessonProgressDto>> CompleteLessonAsync(int maHoSoHocSinh, int maBaiHoc, int? thoiGianHocGiay, CancellationToken ct = default);
    Task<Tv2ServiceResult<CourseFavoriteResultDto>> ToggleFavoriteAsync(int maHoSoHocSinh, int maKhoaHoc, CancellationToken ct = default);
}

/// <summary>
/// TV2 — Trợ lý AI Tutor & kiểm soát quota theo ngày (giờ Việt Nam), hạn mức theo gói Premium.
/// </summary>
public interface IAiTutorService
{
    Task<AiQuotaDto> GetQuotaAsync(int maHoSoHocSinh, CancellationToken ct = default);
    Task<Tv2ServiceResult<AiTutorAnswerDto>> AskAsync(int maHoSoHocSinh, AskAiTutorRequest request, CancellationToken ct = default);
    /// <summary>Thông tin bài học để AI Tutor trả lời theo ngữ cảnh bài; chỉ trả khi học sinh được xem bài đó.</summary>
    Task<Tv2ServiceResult<AiLessonContextDto>> GetLessonContextAsync(int maHoSoHocSinh, int maBaiHoc, CancellationToken ct = default);
}

/// <summary>
/// Cổng sinh văn bản của nhà cung cấp AI (mặc định Gemini). Trả null khi lỗi/không cấu hình để AiTutorService
/// trả lời dự phòng và KHÔNG trừ lượt của học sinh.
/// </summary>
public interface IAiTextGenerator
{
    bool IsConfigured { get; }
    Task<string?> GenerateAsync(string systemPrompt, string userMessage, CancellationToken ct = default);

    /// <summary>
    /// Hỏi kèm các tin nhắn trước của cuộc trò chuyện. Mặc định (nhà cung cấp chưa hỗ trợ nhiều lượt) gộp lịch sử
    /// vào một tin nhắn; Gemini ghi đè để gửi đúng dạng hội thoại nhiều lượt.
    /// </summary>
    Task<string?> GenerateChatAsync(string systemPrompt, IReadOnlyList<AiChatMessage> history, string userMessage, CancellationToken ct = default)
        => history.Count == 0
            ? GenerateAsync(systemPrompt, userMessage, ct)
            : GenerateAsync(systemPrompt,
                "Các tin nhắn trước:\n" + string.Join("\n", history.Select(m => (m.LaHocSinh ? "Học sinh: " : "Gia sư: ") + m.NoiDung)) +
                "\n\nCâu hỏi mới của học sinh:\n" + userMessage, ct);

    /// <summary>Hỏi kèm ảnh. Nhà cung cấp không đọc được ảnh thì trả null → AiTutorService trả lời dự phòng và hoàn lượt.</summary>
    Task<string?> GenerateChatAsync(string systemPrompt, IReadOnlyList<AiChatMessage> history, string userMessage,
        IReadOnlyList<AiImageInput> images, CancellationToken ct = default)
        => images.Count == 0 ? GenerateChatAsync(systemPrompt, history, userMessage, ct) : Task.FromResult<string?>(null);
}

/// <summary>Một tin nhắn đã được làm sạch trong lịch sử trò chuyện AI.</summary>
public sealed record AiChatMessage(bool LaHocSinh, string NoiDung);

/// <summary>Ảnh đã kiểm tra (định dạng, dung lượng) gửi kèm câu hỏi mới.</summary>
public sealed record AiImageInput(string MimeType, string Base64);

/// <summary>
/// Cấu hình học bài (appsettings "Tv2:LessonMinStudySeconds"): thời gian học tối thiểu tối đa bao nhiêu giây trước khi
/// được đánh dấu hoàn thành. Mặc định 120; đặt 0 để tắt luật (CI chạy test tự động bấm hoàn thành ngay).
/// </summary>
public sealed class Tv2CourseOptions
{
    public int ThoiGianHocToiDaGiay { get; set; } = 120;
}

/// <summary>Cấu hình hạn mức AI Tutor (đọc từ appsettings "Tv2:AiQuotaFree" / "Tv2:AiQuotaPremium").</summary>
public sealed class Tv2AiTutorOptions
{
    public int QuotaFree { get; set; } = 20;
    public int QuotaPremium { get; set; } = 100;
}
