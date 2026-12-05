using System.Text;
using System.Text.Json;
using DONET_Academy.Core.Interfaces;

namespace DONET_Academy.Backend.Services;

/// <summary>
/// TV2 — Gọi Gemini API (REST generateContent) cho AI Tutor.
/// Cấu hình (KHÔNG commit key lên Git — dùng user-secrets hoặc biến môi trường):
///   dotnet user-secrets set "Tv2:Gemini:ApiKey" "&lt;key&gt;" --project DONET_Academy.Backend
///   (tùy chọn) "Tv2:Gemini:Model" — mặc định gemini-flash-latest
/// Lỗi mạng / hết quota Gemini / chưa cấu hình → trả null để AiTutorService trả lời dự phòng và hoàn lượt.
/// </summary>
public sealed class Tv2GeminiTextGenerator(HttpClient http, IConfiguration config, ILogger<Tv2GeminiTextGenerator> logger) : IAiTextGenerator
{
    private const string DefaultModel = "gemini-flash-latest"; // alias luôn trỏ bản Flash mới nhất; key AQ. mới không chắc được cấp gemini-2.5-flash

    private string? ApiKey => config["Tv2:Gemini:ApiKey"];
    private string Model => string.IsNullOrWhiteSpace(config["Tv2:Gemini:Model"]) ? DefaultModel : config["Tv2:Gemini:Model"]!.Trim();

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>
    /// Model "suy nghĩ" (Gemini 3.x, gemini-flash-latest) có thể mất >17s → bị cắt và rơi về câu dự phòng.
    /// Với gia sư THPT, mức suy nghĩ "low" đủ dùng và nhanh hơn nhiều. Dòng 1.x/2.x không có thinkingLevel
    /// (gửi vào sẽ bị 400) nên bỏ qua. Ghi đè bằng cấu hình Tv2:Gemini:ThinkingLevel ("none" = không gửi).
    /// </summary>
    private object BuildGenerationConfig()
    {
        var level = config["Tv2:Gemini:ThinkingLevel"] ?? "low";
        if (level.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)) level = "";
        var model = Model.ToLowerInvariant();
        var hoTroThinkingLevel = !model.StartsWith("gemini-1") && !model.StartsWith("gemini-2");
        return hoTroThinkingLevel && !string.IsNullOrWhiteSpace(level)
            ? new { temperature = 0.4, maxOutputTokens = 2048, thinkingConfig = new { thinkingLevel = level.Trim() } }
            : new { temperature = 0.4, maxOutputTokens = 2048 };
    }

    public async Task<string?> GenerateAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
    {
        if (!IsConfigured) return null;

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(Model)}:generateContent";
        var payload = new
        {
            systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = userMessage } } } },
            generationConfig = BuildGenerationConfig()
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
