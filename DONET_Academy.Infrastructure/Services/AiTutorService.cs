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
    IExamActivityService examActivity,
    ILogger<AiTutorService> logger) : IAiTutorService
{
    private const string SystemPrompt =
        "Bạn là \"Bé Chim Hoàng Anh\", gia sư AI của DONET Academy dành cho học sinh THPT Việt Nam (lớp 10-12). " +
        "Luôn trả lời bằng tiếng Việt, thân thiện, ngắn gọn, đúng chương trình GDPT 2018. " +
        "Với bài tập: hướng dẫn từng bước, giải thích vì sao, nêu công thức sử dụng, rồi mới đưa đáp số. " +
        "Chỉ hỗ trợ học tập: câu hỏi không liên quan đến học tập (giải trí, game, phim ảnh, mua bán, chuyện riêng...) thì không trả lời nội dung đó. " +
        "Không bịa số liệu; nếu đề bài thiếu dữ kiện thì hỏi lại học sinh. " +
        "Có thể dựa vào các tin nhắn trước trong cuộc trò chuyện khi học sinh hỏi tiếp (ví dụ \"giải thích lại bước 2\"). " +
        "Trình bày dạng văn bản thường để hiển thị trong khung chat: không dùng LaTeX hay ký hiệu $, không dùng tiêu đề #, " +
        "viết công thức bằng ký tự Unicode (x², x³, √, π, ≤, ≥, ∫, Δ); có thể dùng gạch đầu dòng và **in đậm** cho ý chính.";

    /// <summary>Cách trình bày riêng của từng môn (dùng cho môn học sinh chọn hoặc môn AI tự nhận ra).</summary>
    internal static string SubjectStyle(string ten)
    {
        // So khớp không dấu theo tên môn đầy đủ: "lí" đơn lẻ sẽ khớp nhầm "Địa lí", "hóa" khớp nhầm "Văn hóa".
        var key = " " + KhongDau(ten) + " ";
        return
            key.Contains(" toan") ? "Trình bày lời giải từng bước có đánh số, nêu định lí hoặc công thức áp dụng ở mỗi bước và kiểm tra lại đáp số; với câu trắc nghiệm có thể gợi ý thêm cách bấm máy tính cầm tay." :
            key.Contains("vat li") ? "Tóm tắt dữ kiện kèm đơn vị SI, chọn công thức, thay số có đơn vị, rồi giải thích ý nghĩa vật lí của kết quả." :
            key.Contains("hoa hoc") || key.Trim() == "hoa" ? "Viết phương trình phản ứng đã cân bằng kèm điều kiện, tính theo số mol từng bước và nêu hiện tượng quan sát được khi có." :
            key.Contains("sinh hoc") || key.Trim() == "sinh" ? "Giải thích cơ chế theo trình tự ngắn gọn; với bài di truyền thì viết sơ đồ lai, kiểu gen, kiểu hình và tỉ lệ." :
            key.Contains("ngu van") || key.Trim() == "van" ? "Hướng dẫn lập dàn ý (mở bài, thân bài, kết bài), gợi ý luận điểm và dẫn chứng; không viết hộ trọn bài văn, chỉ viết mẫu một đoạn ngắn khi học sinh yêu cầu." :
            key.Contains("tieng anh") || key.Trim() == "anh" ? "Giải thích bằng tiếng Việt, ví dụ bằng tiếng Anh; với ngữ pháp nêu cấu trúc và 2-3 câu ví dụ; với câu trắc nghiệm giải thích vì sao đáp án đúng và vì sao các phương án còn lại sai." :
            $"Trả lời bám sát kiến thức môn {ten} THPT.";
    }

    /// <summary>
    /// Hướng dẫn theo môn + yêu cầu AI tự xác định môn thật của câu hỏi. Dòng đầu câu trả lời phải là thẻ [MÔN: ...]
    /// (server bóc thẻ này ra để tự chuyển môn trên giao diện khi học sinh chọn nhầm).
    /// </summary>
    internal static string SubjectInstruction(string? monHoc, IReadOnlyList<string> danhSachMon)
    {
        var dsMon = string.Join(", ", danhSachMon);
        var cachTungMon = string.Join(" ", danhSachMon.Select(m => $"Môn {m}: {SubjectStyle(m)}"));
        var chon = string.IsNullOrWhiteSpace(monHoc)
            ? " Học sinh chưa chọn môn."
            : $" Cuộc trò chuyện đang ở môn {monHoc.Trim()} (hoặc học sinh ưu tiên môn này): câu hỏi mơ hồ giữa nhiều môn thì hiểu theo môn {monHoc.Trim()}.";
        return chon +
               " Hãy tự xác định câu hỏi thực sự thuộc môn nào và trả lời đầy đủ theo cách của môn đó (kể cả khi khác môn học sinh đã chọn: không từ chối vì chọn nhầm môn, không bắt đổi môn)." +
               $" Dòng đầu tiên của câu trả lời BẮT BUỘC đúng dạng [MÔN: <tên môn>] với tên môn lấy đúng từ danh sách: {dsMon}; câu hỏi học tập nhưng không thuộc môn nào trong danh sách thì ghi [MÔN: Khác]. Sau đó xuống dòng rồi mới trả lời." +
               $" Nếu CHẮC CHẮN câu hỏi không liên quan đến học tập thì chỉ ghi đúng một dòng {TheNgoaiHocTap} và không viết gì thêm; còn phân vân thì coi là câu hỏi học tập." +
               " Với câu hỏi tiếp nối trong cùng cuộc trò chuyện thì giữ môn của câu trước, trừ khi nội dung rõ ràng đã sang môn khác." +
               " Cách trình bày theo môn: " + cachTungMon;
    }

    private static readonly System.Text.RegularExpressions.Regex TheMon = new(
        @"^\s*[*_]*\s*\[\s*m[ôo]n\s*:\s*([^\]\r\n]{1,60})\][*_]*\s*",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>Bóc thẻ [MÔN: ...] ở đầu câu trả lời; trả về câu trả lời sạch và tên môn khớp danh sách (null nếu không khớp).</summary>
    internal static (string TraLoi, string? MonHoc) ExtractSubject(string traLoi, IReadOnlyList<string> danhSachMon)
    {
        var m = TheMon.Match(traLoi);
        if (!m.Success) return (traLoi.Trim(), null);
        var ten = KhongDau(m.Groups[1].Value.Trim().Trim('*', '"', '\'', ' '));
        // So khớp không dấu để chấp nhận "Vật lý"/"Vật lí", "Hoá"/"Hóa", "Toán"/"Toán học".
        var khop = ten.Length < 3 ? null :
            danhSachMon.FirstOrDefault(x => KhongDau(x) == ten)
            ?? danhSachMon.FirstOrDefault(x => KhongDau(x).StartsWith(ten) || ten.StartsWith(KhongDau(x)));
        return (traLoi[m.Length..].Trim(), khop);
    }

    /// <summary>Thẻ AI ghi khi câu hỏi không liên quan học tập; server thay bằng câu từ chối cố định và hoàn lượt.</summary>
    internal const string TheNgoaiHocTap = "[MÔN: Ngoài học tập]";

    internal const string TraLoiNgoaiHocTap =
        "Mình là gia sư AI nên chỉ hỗ trợ các câu hỏi về học tập thôi nha. " +
        "Bạn thử hỏi về bài học, bài tập hoặc kiến thức các môn THPT nhé! (Câu hỏi này không bị trừ lượt.)";

    /// <summary>Câu trả lời mở đầu bằng thẻ [MÔN: Ngoài học tập] (chấp nhận viết không dấu, khác hoa/thường).</summary>
    internal static bool LaNgoaiHocTap(string traLoi)
    {
        var m = TheMon.Match(traLoi);
        return m.Success && KhongDau(m.Groups[1].Value.Trim().Trim('*', '"', '\'', ' ')).StartsWith("ngoai hoc tap", StringComparison.Ordinal);
    }

    private static string KhongDau(string s)
    {
        var d = s.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(d.Length);
        foreach (var c in d)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Replace('y', 'i');
    }

    private const string CauHoiMacDinhKhiChiCoAnh = "Em gửi ảnh. Hãy đọc nội dung trong ảnh và hướng dẫn em.";

    private const string HuongDanAnh =
        " Học sinh có gửi kèm ảnh: đọc kỹ ảnh, chép lại ngắn gọn đề bài đọc được trước khi hướng dẫn. " +
        "Nếu ảnh là bài làm của học sinh thì chỉ ra chính xác bước sai và cách sửa. " +
        "Nếu ảnh mờ hoặc thiếu phần đề thì nói rõ phần không đọc được và đề nghị chụp lại. " +
        "Nếu ảnh không liên quan đến học tập thì chỉ ghi đúng một dòng " + TheNgoaiHocTap + ".";

    private static readonly HashSet<string> MimeAnhHopLe = ["image/jpeg", "image/png", "image/webp"];

    /// <summary>
    /// Kiểm tra ảnh trước khi giữ lượt: tối đa 3 ảnh, đúng JPG/PNG/WEBP (đối chiếu cả chữ ký đầu file, không tin MimeType),
    /// base64 hợp lệ và không quá 4MB mỗi ảnh.
    /// </summary>
    internal static (List<AiImageInput> Images, string? Error) ValidateImages(IEnumerable<AiImageDto?>? hinhAnh)
    {
        var list = (hinhAnh ?? []).Where(x => x != null && !string.IsNullOrWhiteSpace(x.DuLieuBase64)).ToList();
        if (list.Count > Tv2Rules.SoAnhAiToiDa) return ([], $"Mỗi tin nhắn gửi tối đa {Tv2Rules.SoAnhAiToiDa} ảnh.");
        var result = new List<AiImageInput>();
        foreach (var img in list)
        {
            var mime = img!.MimeType?.Trim().ToLowerInvariant() ?? string.Empty;
            if (!MimeAnhHopLe.Contains(mime)) return ([], "Chỉ nhận ảnh JPG, PNG hoặc WEBP.");
            var b64 = img.DuLieuBase64!.Trim();
            var comma = b64.IndexOf(',');
            if (b64.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && comma > 0) b64 = b64[(comma + 1)..];
            if (b64.Length > (Tv2Rules.KichThuocAnhAiToiDaByte / 3 + 1) * 4) return ([], "Mỗi ảnh tối đa 4MB.");
            var buffer = new byte[b64.Length * 3 / 4 + 3];
            if (!Convert.TryFromBase64String(b64, buffer, out var len) || len == 0) return ([], "Dữ liệu ảnh không hợp lệ.");
            if (len > Tv2Rules.KichThuocAnhAiToiDaByte) return ([], "Mỗi ảnh tối đa 4MB.");
            var b = buffer.AsSpan(0, len);
            var dungDinhDang = mime switch
            {
                "image/jpeg" => b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
                "image/png" => b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47,
                "image/webp" => b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P',
                _ => false
            };
            if (!dungDinhDang) return ([], "Tệp gửi lên không phải ảnh hợp lệ.");
            result.Add(new AiImageInput(mime, b64));
        }
        return (result, null);
    }

    /// <summary>
    /// Làm sạch lịch sử do trình duyệt gửi: bỏ tin rỗng/vai trò lạ, cắt độ dài, giữ tối đa N lượt gần nhất,
    /// bắt đầu bằng tin của học sinh và gộp các tin liên tiếp cùng vai trò (Gemini yêu cầu xen kẽ).
    /// </summary>
    internal static List<AiChatMessage> SanitizeHistory(IEnumerable<AiChatTurnDto>? lichSu)
    {
        var items = new List<AiChatMessage>();
        foreach (var t in lichSu ?? [])
        {
            var noiDung = t?.NoiDung?.Trim();
            if (string.IsNullOrEmpty(noiDung)) continue;
            bool laHocSinh;
            switch (t!.VaiTro?.Trim().ToLowerInvariant())
            {
                case "user": case "hocsinh": laHocSinh = true; break;
                case "model": case "ai": laHocSinh = false; break;
                default: continue;
            }
            if (noiDung.Length > Tv2Rules.DoDaiTinNhanNhoToiDa) noiDung = noiDung[..Tv2Rules.DoDaiTinNhanNhoToiDa] + "…";
            if (items.Count > 0 && items[^1].LaHocSinh == laHocSinh)
                items[^1] = items[^1] with { NoiDung = items[^1].NoiDung + "\n" + noiDung };
            else
                items.Add(new AiChatMessage(laHocSinh, noiDung));
        }
        var max = Tv2Rules.SoLuotNhoAiToiDa * 2;
        if (items.Count > max) items = items[^max..];
        while (items.Count > 0 && !items[0].LaHocSinh) items.RemoveAt(0);   // phải mở đầu bằng học sinh
        if (items.Count > 0 && items[^1].LaHocSinh) items.RemoveAt(items.Count - 1); // câu hỏi mới sẽ là tin học sinh kế tiếp
        return items;
    }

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
        if (state == null) return new AiQuotaDto(0, 0, 0, false, Tv2Shared.TodayVn);
        // TV3 cung cấp trạng thái lượt thi: đang thi tính giờ thì trang AI Tutor khóa ô hỏi.
        return Map(state) with { DangLamBaiThi = await examActivity.DangLamBaiThiAsync(maHoSoHocSinh, ct) };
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

    private static string FallbackAnswer() =>
        "Trợ lý AI đang tạm thời bận nên chưa trả lời được câu này (bạn KHÔNG bị trừ lượt). " +
        "Trong lúc chờ, bạn có thể: (1) xem lại bài giảng liên quan trong mục Khóa học, " +
        "(2) đăng câu hỏi lên Diễn đàn cộng đồng để thầy cô và bạn bè hỗ trợ, " +
        "hoặc (3) thử hỏi lại sau ít phút.";

    private sealed record LessonContext(AiLessonContextDto Dto, string? NoiDung);

    /// <summary>Bài học học sinh đang hỏi: chỉ nhận bài học sinh được xem (đã mua khóa, hoặc bài Học thử của khóa đang phát hành).</summary>
    private async Task<(LessonContext? Ctx, string? Loi)> LoadLessonContextAsync(int maHoSoHocSinh, int maBaiHoc, CancellationToken ct)
    {
        var row = await db.BaiHocs.AsNoTracking()
            .Where(b => b.MaBaiHoc == maBaiHoc)
            .Select(b => new
            {
                b.MaBaiHoc, b.TieuDe, b.NoiDung, b.MienPhiXemTruoc,
                b.ChuongHoc!.MaKhoaHoc,
                b.ChuongHoc.KhoaHoc!.TenKhoaHoc,
                b.ChuongHoc.KhoaHoc.DaPhatHanh,
                MonHoc = b.ChuongHoc.KhoaHoc.MonHoc!.TenMonHoc,
                MonDangMo = b.ChuongHoc.KhoaHoc.MonHoc.TrangThai
            })
            .FirstOrDefaultAsync(ct);
        if (row == null) return (null, "Không tìm thấy bài học.");
        var daMua = await db.DangKyKhoaHocs.AnyAsync(d => d.MaHoSoHocSinh == maHoSoHocSinh && d.MaKhoaHoc == row.MaKhoaHoc && d.TrangThai, ct);
        if (!daMua && !(row.MienPhiXemTruoc && row.DaPhatHanh && row.MonDangMo))
            return (null, "Bạn cần đăng ký khóa học để hỏi AI về bài này.");
        return (new LessonContext(new AiLessonContextDto(row.MaBaiHoc, row.TieuDe, row.MaKhoaHoc, row.TenKhoaHoc, row.MonHoc), row.NoiDung), null);
    }

    public async Task<Tv2ServiceResult<AiLessonContextDto>> GetLessonContextAsync(int maHoSoHocSinh, int maBaiHoc, CancellationToken ct = default)
    {
        var (ctx, loi) = await LoadLessonContextAsync(maHoSoHocSinh, maBaiHoc, ct);
        return ctx == null
            ? Tv2ServiceResult<AiLessonContextDto>.Fail(loi!, loi == "Không tìm thấy bài học." ? 404 : 403)
            : Tv2ServiceResult<AiLessonContextDto>.Ok(ctx.Dto);
    }

    /// <summary>Hướng dẫn thêm cho AI khi học sinh hỏi từ trang học: bám nội dung bài đang học.</summary>
    private static string LessonInstruction(LessonContext ctx)
    {
        var noiDung = (ctx.NoiDung ?? string.Empty).Trim();
        if (noiDung.Length > Tv2Rules.DoDaiNoiDungBaiChoAiToiDa) noiDung = noiDung[..Tv2Rules.DoDaiNoiDungBaiChoAiToiDa] + "…";
        return $"\n\nNGỮ CẢNH BÀI HỌC: Học sinh đang học bài \"{ctx.Dto.TieuDe}\" thuộc khóa \"{ctx.Dto.TenKhoaHoc}\" (môn {ctx.Dto.MonHoc})." +
               (noiDung.Length > 0 ? $" Tóm tắt nội dung bài: {noiDung}" : string.Empty) +
               " Khi câu hỏi liên quan, hãy giải thích bám sát bài này và dùng đúng thuật ngữ của bài; " +
               "nếu học sinh nhờ tóm tắt hay ra câu hỏi tự kiểm tra thì dựa trên nội dung bài. Câu hỏi học tập không liên quan bài này thì vẫn trả lời bình thường.";
    }

    public async Task<Tv2ServiceResult<AiTutorAnswerDto>> AskAsync(int maHoSoHocSinh, AskAiTutorRequest request, CancellationToken ct = default)
    {
        var cauHoi = request.CauHoi?.Trim() ?? string.Empty;
        var (anh, loiAnh) = ValidateImages(request.HinhAnh);
        if (loiAnh != null) return Tv2ServiceResult<AiTutorAnswerDto>.Fail(loiAnh);
        if (cauHoi.Length > Tv2Rules.DoDaiCauHoiAiToiDa)
            return Tv2ServiceResult<AiTutorAnswerDto>.Fail($"Câu hỏi tối đa {Tv2Rules.DoDaiCauHoiAiToiDa} ký tự.");
        if (anh.Count == 0 && cauHoi.Length < 2)
            return Tv2ServiceResult<AiTutorAnswerDto>.Fail("Vui lòng nhập câu hỏi (ít nhất 2 ký tự) hoặc gửi kèm ảnh đề bài.");
        if (cauHoi.Length == 0) cauHoi = CauHoiMacDinhKhiChiCoAnh;

        // Môn phải là môn đang hoạt động (đúng danh sách ô chọn môn) — kiểm tra TRƯỚC khi giữ lượt.
        var danhSachMon = (await db.MonHocs.AsNoTracking()
                .Where(m => m.TrangThai)
                .OrderBy(m => m.MaMonHoc)
                .Select(m => m.TenMonHoc)
                .ToListAsync(ct))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        // Môn ưu tiên:
        //  • đang hoạt động → dùng;
        //  • có trong hệ thống nhưng Admin đã ẩn (cuộc trò chuyện cũ trên trình duyệt còn lưu tên môn; bài của khóa thuộc
        //    môn đã ẩn mà học sinh đã mua) → bỏ qua, AI tự nhận môn — không chặn câu hỏi;
        //  • không hề tồn tại (gõ tay / gọi API sai) → báo lỗi, không giữ lượt.
        string? monHoc = null;
        if (!string.IsNullOrWhiteSpace(request.MonHoc))
        {
            var ten = request.MonHoc.Trim();
            monHoc = danhSachMon.FirstOrDefault(m => string.Equals(m, ten, StringComparison.OrdinalIgnoreCase));
            if (monHoc == null && !await db.MonHocs.AsNoTracking().AnyAsync(m => m.TenMonHoc.ToLower() == ten.ToLower(), ct))
                return Tv2ServiceResult<AiTutorAnswerDto>.Fail("Môn học không hợp lệ hoặc đã ngừng sử dụng.");
        }
        // Hỏi từ trang học ("Hỏi AI về bài này"): kiểm tra quyền xem bài TRƯỚC khi giữ lượt; chưa chọn môn thì lấy môn của bài.
        LessonContext? baiHoc = null;
        if (request.MaBaiHoc is int maBai)
        {
            var (ctxBai, loiBai) = await LoadLessonContextAsync(maHoSoHocSinh, maBai, ct);
            if (ctxBai == null) return Tv2ServiceResult<AiTutorAnswerDto>.Fail(loiBai!, 403);
            baiHoc = ctxBai;
            monHoc ??= danhSachMon.FirstOrDefault(m => string.Equals(m, ctxBai.Dto.MonHoc, StringComparison.OrdinalIgnoreCase));
        }
        var lichSu = SanitizeHistory(request.LichSu);

        var state = await LoadStateAsync(maHoSoHocSinh, ct);
        if (state == null) return Tv2ServiceResult<AiTutorAnswerDto>.Fail("Không tìm thấy hồ sơ học sinh.", 404);

        // Chống gian lận (phối hợp TV3): đang có lượt thi tính giờ chưa nộp, còn hạn → không trả lời, không trừ lượt.
        if (await examActivity.DangLamBaiThiAsync(maHoSoHocSinh, ct))
            return Tv2ServiceResult<AiTutorAnswerDto>.Fail(Tv2Rules.AiKhoaKhiDangThi, 403);

        string HetLuot() => state.LaPremium
            ? $"Bạn đã dùng hết {state.HanMuc} lượt hỏi AI hôm nay. Lượt hỏi sẽ được làm mới lúc 0h."
            : $"Bạn đã dùng hết {state.HanMuc} lượt hỏi AI miễn phí hôm nay. Nâng cấp Premium để có {options.QuotaPremium} lượt/ngày.";

        if (state.Quota.SoLuotDaDung >= state.HanMuc || !await ReserveAsync(state, ct))
            return Tv2ServiceResult<AiTutorAnswerDto>.Fail(HetLuot(), 429);

        string? traLoi = null;
        try
        {
            if (aiTextGenerator.IsConfigured)
                traLoi = await aiTextGenerator.GenerateChatAsync(
                    SystemPrompt + SubjectInstruction(monHoc, danhSachMon) + (baiHoc != null ? LessonInstruction(baiHoc) : string.Empty) +
                    (anh.Count > 0 ? HuongDanAnh : string.Empty), lichSu, cauHoi, anh, ct);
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

        // Câu hỏi ngoài học tập: không dùng nội dung AI viết, trả câu từ chối cố định, hoàn lượt, không tính nhiệm vụ.
        if (LaNgoaiHocTap(traLoi))
        {
            await RefundAsync(state);
            return Tv2ServiceResult<AiTutorAnswerDto>.Ok(
                new AiTutorAnswerDto(TraLoiNgoaiHocTap, false, Map(state)),
                "Câu hỏi không liên quan học tập — không bị trừ lượt.");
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

        var (traLoiSach, monPhatHien) = ExtractSubject(traLoi, danhSachMon);
        if (traLoiSach.Length == 0) traLoiSach = traLoi.Trim();
        return Tv2ServiceResult<AiTutorAnswerDto>.Ok(new AiTutorAnswerDto(traLoiSach, false, Map(state), monPhatHien));
    }
}
