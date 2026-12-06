using System.Text;
using System.Text.Json;
using DONET_Academy.Core.Interfaces;

namespace DONET_Academy.Backend.Services;

/// <summary>
/// TV2 — Gọi Gemini API (REST generateContent) cho AI Tutor.
/// Cấu hình (KHÔNG commit key lên Git — dùng user-secrets hoặc biến môi trường):
///   dotnet user-secrets set "Tv2:Gemini:ApiKey" "&lt;key&gt;" --project DONET_Academy.Backend
///   (tùy chọn) "Tv2:Gemini:Model" — mặc định gemini-flash-lite-latest
/// Lỗi mạng / hết quota Gemini / chưa cấu hình → trả null để AiTutorService trả lời dự phòng và hoàn lượt.
/// </summary>
public sealed class Tv2GeminiTextGenerator(HttpClient http, IConfiguration config, ILogger<Tv2GeminiTextGenerator> logger) : IAiTextGenerator
{
    private const string DefaultModel = "gemini-flash-lite-latest"; // nhanh (~1s), ổn định hơn bản flash khi Gemini quá tải; đủ cho gia sư THPT

    private string? ApiKey => config["Tv2:Gemini:ApiKey"];
    private string Model => string.IsNullOrWhiteSpace(config["Tv2:Gemini:Model"]) ? DefaultModel : config["Tv2:Gemini:Model"]!.Trim();

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    public Task<string?> GenerateAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
        => GenerateChatAsync(systemPrompt, [], userMessage, [], ct);

    public Task<string?> GenerateChatAsync(string systemPrompt, IReadOnlyList<AiChatMessage> history, string userMessage, CancellationToken ct = default)
        => GenerateChatAsync(systemPrompt, history, userMessage, [], ct);

    /// <summary>
    /// Hội thoại nhiều lượt: lịch sử (đã làm sạch, xen kẽ học sinh/AI) + câu hỏi mới (kèm 0–3 ảnh dạng inlineData).
    /// Gemini báo 429 (quá nhiều yêu cầu/phút) hoặc 503 (quá tải) → tự thử lại 1 lần sau ~1,2 giây nếu còn đủ thời gian.
    /// </summary>
    public async Task<string?> GenerateChatAsync(string systemPrompt, IReadOnlyList<AiChatMessage> history, string userMessage,
        IReadOnlyList<AiImageInput> images, CancellationToken ct = default)
    {
        if (!IsConfigured) return null;

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(Model)}:generateContent";
        var newParts = images
            .Select(i => (object)new { inlineData = new { mimeType = i.MimeType, data = i.Base64 } })
            .Append(new { text = userMessage })
            .ToArray();
        var contents = history
            .Select(m => new { role = m.LaHocSinh ? "user" : "model", parts = new object[] { new { text = m.NoiDung } } })
            .Append(new { role = "user", parts = newParts })
            .ToArray();
        var json = JsonSerializer.Serialize(new
        {
            systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
            contents,
            generationConfig = new { temperature = 0.4, maxOutputTokens = 2048 }
        });

        // Tổng thời gian (kể cả lần thử lại) phải dưới mức chờ của Web → Backend (20 giây).
        var started = DateTime.UtcNow;
        var budget = TimeSpan.FromSeconds(16);

        try
        {
            HttpResponseMessage response;
            for (var attempt = 1; ; attempt++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
                request.Headers.Add("x-goog-api-key", ApiKey);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(budget - (DateTime.UtcNow - started));
                response = await http.SendAsync(request, timeout.Token);
                var status = (int)response.StatusCode;
                if (response.IsSuccessStatusCode) break;

                logger.LogWarning("Gemini trả về HTTP {Status} (model {Model}, lần {Attempt})", status, Model, attempt);
                var conLai = budget - (DateTime.UtcNow - started);
                if (attempt >= 2 || status is not (429 or 503) || conLai < TimeSpan.FromSeconds(6))
                {
                    response.Dispose();
                    return null;
                }
                response.Dispose();
                await Task.Delay(TimeSpan.FromMilliseconds(1200), ct);
            }

            using var _ = response;
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array || candidates.GetArrayLength() == 0)
                return null;

            var first = candidates[0];
            if (!first.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
                return null;

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True) continue;
                if (part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                    sb.Append(text.GetString());
            }
            var result = sb.ToString().Trim();
            return result.Length == 0 ? null : result;
        }
        catch (Exception ex) when ((ex is HttpRequestException or JsonException or TaskCanceledException) && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Không gọi được Gemini (model {Model})", Model);
            return null;
        }
    }
}
