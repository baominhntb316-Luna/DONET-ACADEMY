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
        => GenerateChatAsync(systemPrompt, [], userMessage, ct);

    /// <summary>Hội thoại nhiều lượt: lịch sử (đã làm sạch, xen kẽ học sinh/AI) + câu hỏi mới.</summary>
    public async Task<string?> GenerateChatAsync(string systemPrompt, IReadOnlyList<AiChatMessage> history, string userMessage, CancellationToken ct = default)
    {
        if (!IsConfigured) return null;

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(Model)}:generateContent";
        var contents = history
            .Select(m => new { role = m.LaHocSinh ? "user" : "model", parts = new[] { new { text = m.NoiDung } } })
            .Append(new { role = "user", parts = new[] { new { text = userMessage } } })
            .ToArray();
        var payload = new
        {
            systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
            contents,
            generationConfig = new { temperature = 0.4, maxOutputTokens = 2048 }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", ApiKey);

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini trả về HTTP {Status} (model {Model})", (int)response.StatusCode, Model);
                return null;
            }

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
