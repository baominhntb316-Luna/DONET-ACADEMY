using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// TV2 — Module 3.19: Trợ lý AI Tutor & kiểm soát quota theo ngày.
/// Quy tắc:
///  • Hạn mức KHÔNG lưu cứng: tính mỗi lần theo gói Premium còn hạn (NgayHetHanPremium > hiện tại)
///    → mua/hết hạn Premium là hạn mức đổi ngay, TV1 không cần sửa gì.
///  • Reset lượt lúc 0h giờ Việt Nam (UTC+7).
///  • Giữ chỗ 1 lượt bằng câu lệnh cập nhật nguyên tử (SQL Server) để mở nhiều tab không vượt quota;
///    AI lỗi / chưa cấu hình / người dùng hủy → hoàn lại lượt, trả lời dự phòng (không trừ lượt).
/// </summary>
public sealed class AiTutorService(
    ApplicationDbContext db,
    IAiTextGenerator aiTextGenerator,
    Tv2AiTutorOptions options,
    MissionProgressService missions,
    ILogger<AiTutorService> logger) : IAiTutorService
{
    private const string SystemPrompt =
        "Bạn là \"Bé Chim Hoàng Anh\", gia sư AI của DONET Academy dành cho học sinh THPT Việt Nam (lớp 10-12). " +
        "Luôn trả lời bằng tiếng Việt, thân thiện, ngắn gọn, đúng chương trình GDPT 2018. " +
        "Với bài tập: hướng dẫn từng bước, giải thích vì sao, nêu công thức sử dụng, rồi mới đưa đáp số. " +
        "Nếu câu hỏi không liên quan đến học tập, lịch sự từ chối và gợi ý hỏi về bài học. " +
        "Không bịa số liệu; nếu đề bài thiếu dữ kiện thì hỏi lại học sinh. " +
        "Trình bày dạng văn bản thường để hiển thị trong khung chat: không dùng LaTeX hay ký hiệu $, " +
        "viết công thức bằng ký tự Unicode (x², x³, √, π, ≤, ≥, ∫, Δ); có thể dùng gạch đầu dòng và **in đậm** cho ý chính.";

    private static int _aiMissionSeq = (int)(DateTime.UtcNow.Ticks % 1_000_000);

    private sealed record QuotaState(QuotaAI Quota, bool LaPremium, int HanMuc);

    private static AiQuotaDto Map(QuotaState s) => new(
        s.Quota.SoLuotDaDung,
        s.HanMuc,
        Math.Max(0, s.HanMuc - s.Quota.SoLuotDaDung),
        s.LaPremium,
        Tv2Shared.TodayVn);

    /// <summary>
    /// Tải (hoặc tạo) dòng quota HÔM NAY của học sinh (mỗi ngày giờ VN một dòng — giữ lịch sử cho Admin),
    /// đồng bộ hạn mức theo Premium.
    /// </summary>
    private async Task<QuotaState?> LoadStateAsync(int maHoSoHocSinh, CancellationToken ct, bool retried = false)
    {
        var student = await db.HoSoHocSinhs
            .AsNoTracking()
            .Where(h => h.MaHoSoHocSinh == maHoSoHocSinh)
            .Select(h => new { h.MaGoiPremium, h.NgayHetHanPremium })
            .FirstOrDefaultAsync(ct);
        if (student == null) return null;

        var today = Tv2Shared.TodayVn;
        var laPremium = student.MaGoiPremium.HasValue && student.NgayHetHanPremium.HasValue && student.NgayHetHanPremium.Value > DateTime.UtcNow;
        var hanMuc = Math.Max(0, laPremium ? options.QuotaPremium : options.QuotaFree);

        var quota = await db.QuotaAIs
            .FirstOrDefaultAsync(q => q.MaHoSoHocSinh == maHoSoHocSinh && q.NgayReset == today, ct);
        var changed = false;
        if (quota == null)
        {
            quota = new QuotaAI { MaHoSoHocSinh = maHoSoHocSinh, SoLuotDaDung = 0, NgayReset = today, SoLuotToiDaNgay = hanMuc };
            db.QuotaAIs.Add(quota);
            changed = true;
        }
        if (quota.SoLuotToiDaNgay != hanMuc)
        {
            quota.SoLuotToiDaNgay = hanMuc; // lưu lại để Dashboard (TV3) hiển thị đúng
            changed = true;
        }

        if (changed)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (!retried)
            {
                // 2 request cùng tạo dòng quota hôm nay (unique MaHoSoHocSinh+NgayReset) → tải lại bản request kia đã lưu.
                logger.LogInformation(ex, "Quota AI của HS #{HocSinh} được cập nhật đồng thời, tải lại", maHoSoHocSinh);
                db.ChangeTracker.Clear();
                return await LoadStateAsync(maHoSoHocSinh, ct, retried: true);
            }
        }

        return new QuotaState(quota, laPremium, hanMuc);
    }

    public async Task<AiQuotaDto> GetQuotaAsync(int maHoSoHocSinh, CancellationToken ct = default)
    {
        var state = await LoadStateAsync(maHoSoHocSinh, ct);
        return state == null
            ? new AiQuotaDto(0, 0, 0, false, Tv2Shared.TodayVn)
            : Map(state);
    }

    private async Task<bool> ReserveAsync(QuotaState s, CancellationToken ct)
    {
        if (db.Database.IsRelational())
        {
            var today = s.Quota.NgayReset;
            if (today != Tv2Shared.TodayVn) return false;
            var hanMuc = s.HanMuc;
            var rows = await db.QuotaAIs
                .Where(q => q.MaQuotaAI == s.Quota.MaQuotaAI && q.NgayReset == today && q.SoLuotToiDaNgay == hanMuc && q.SoLuotDaDung < hanMuc)
                .ExecuteUpdateAsync(set => set.SetProperty(q => q.SoLuotDaDung, q => q.SoLuotDaDung + 1), ct);
            if (rows != 1) return false;
            db.Entry(s.Quota).State = EntityState.Detached; // giá trị trong DB đã đổi ngoài change tracker
            s.Quota.SoLuotDaDung += 1;
            return true;
        }

        // In-Memory (demo): không hỗ trợ ExecuteUpdate.
        if (s.Quota.SoLuotDaDung >= s.HanMuc) return false;
        s.Quota.SoLuotDaDung += 1;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task RefundAsync(QuotaState s)
    {
        try
        {
            if (db.Database.IsRelational())
            {
                await db.QuotaAIs
                    .Where(q => q.MaQuotaAI == s.Quota.MaQuotaAI && q.NgayReset == s.Quota.NgayReset && q.SoLuotDaDung > 0)
                    .ExecuteUpdateAsync(set => set.SetProperty(q => q.SoLuotDaDung, q => q.SoLuotDaDung - 1));
            }
            else
            {
                s.Quota.SoLuotDaDung = Math.Max(0, s.Quota.SoLuotDaDung - 1);
                await db.SaveChangesAsync();
                return;
            }
            s.Quota.SoLuotDaDung = Math.Max(0, s.Quota.SoLuotDaDung - 1);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không hoàn được lượt AI cho quota #{Quota}", s.Quota.MaQuotaAI);
        }
    }

    private static string BuildUserMessage(AskAiTutorRequest request) =>
        string.IsNullOrWhiteSpace(request.MonHoc)
            ? request.CauHoi.Trim()
            : $"[Môn: {request.MonHoc.Trim()}]\n{request.CauHoi.Trim()}";

    private static string FallbackAnswer() =>
        "Trợ lý AI đang tạm thời bận nên chưa trả lời được câu này (bạn KHÔNG bị trừ lượt). " +
        "Trong lúc chờ, bạn có thể: (1) xem lại bài giảng liên quan trong mục Khóa học, " +
        "(2) đăng câu hỏi lên Diễn đàn cộng đồng để thầy cô và bạn bè hỗ trợ, " +
        "hoặc (3) thử hỏi lại sau ít phút.";

    public async Task<Tv2ServiceResult<AiTutorAnswerDto>> AskAsync(int maHoSoHocSinh, AskAiTutorRequest request, CancellationToken ct = default)
    {
        var cauHoi = request.CauHoi?.Trim() ?? string.Empty;
        if (cauHoi.Length < 2 || cauHoi.Length > Tv2Rules.DoDaiCauHoiAiToiDa)
            return Tv2ServiceResult<AiTutorAnswerDto>.Fail($"Câu hỏi phải từ 2 đến {Tv2Rules.DoDaiCauHoiAiToiDa} ký tự.");

        var state = await LoadStateAsync(maHoSoHocSinh, ct);
        if (state == null) return Tv2ServiceResult<AiTutorAnswerDto>.Fail("Không tìm thấy hồ sơ học sinh.", 404);

        string HetLuot() => state.LaPremium
            ? $"Bạn đã dùng hết {state.HanMuc} lượt hỏi AI hôm nay. Lượt hỏi sẽ được làm mới lúc 0h."
            : $"Bạn đã dùng hết {state.HanMuc} lượt hỏi AI miễn phí hôm nay. Nâng cấp Premium để có {options.QuotaPremium} lượt/ngày.";

        if (state.Quota.SoLuotDaDung >= state.HanMuc || !await ReserveAsync(state, ct))
            return Tv2ServiceResult<AiTutorAnswerDto>.Fail(HetLuot(), 429);

        string? traLoi = null;
        try
        {
            if (aiTextGenerator.IsConfigured)
                traLoi = await aiTextGenerator.GenerateAsync(SystemPrompt, BuildUserMessage(request with { CauHoi = cauHoi }), ct);
        }
        catch (OperationCanceledException)
        {
            await RefundAsync(state); // người dùng đóng trang/hủy → không mất lượt
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Gọi AI Tutor thất bại cho HS #{HocSinh}", maHoSoHocSinh);
        }

        if (string.IsNullOrWhiteSpace(traLoi))
        {
            await RefundAsync(state);
            return Tv2ServiceResult<AiTutorAnswerDto>.Ok(
                new AiTutorAnswerDto(FallbackAnswer(), true, Map(state)),
                "AI tạm thời không khả dụng — câu hỏi này không bị trừ lượt.");
        }

        // Nhiệm vụ "Hỏi AI" (TV3): dùng mã nguồn tăng đơn điệu (Interlocked) để không va chạm SourceId
        // khi có request đồng thời bị lỗi/hoàn lượt trước đó.
        var missionSourceId = Interlocked.Increment(ref _aiMissionSeq);
        await Tv2Shared.TryRecordMissionAsync(db, missions, logger, maHoSoHocSinh, Tv2Rules.NhiemVuHoiAi, missionSourceId);
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không lưu được tiến độ nhiệm vụ hỏi AI cho HS #{HocSinh}", maHoSoHocSinh);
            db.ChangeTracker.Clear();
        }

        return Tv2ServiceResult<AiTutorAnswerDto>.Ok(new AiTutorAnswerDto(traLoi.Trim(), false, Map(state)));
    }
}
