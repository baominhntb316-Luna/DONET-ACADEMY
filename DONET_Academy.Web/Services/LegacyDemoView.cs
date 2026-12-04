using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Web.Services;

// Adapter tạm cho giao diện demo của các module TV2–TV5 chưa chuyển sang API thật.
// Khi hoàn thành Backend API thật, kế thừa trực tiếp Controller + inject BackendApiClient + dùng DTO từ Core/Contracts.
public sealed record LegacyPayload(JsonElement Model, Dictionary<string, JsonElement> Data);

public abstract class LegacyDemoController(BackendApiClient api) : Controller
{
    protected BackendApiClient Api { get; } = api;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected async Task<IActionResult> DemoAsync<T>(string action, string? query = null, params (string Key, Type Type)[] viewData)
    {
        string area = RouteData.Values["area"]?.ToString() ?? "";
        string controller = RouteData.Values["controller"]?.ToString() ?? "";
        var result = await Api.SendAsync<LegacyPayload>(HttpMethod.Get, $"api/demo/{area}/{controller}/{action}{query}");
        if (!result.Success || result.Value == null)
            return StatusCode((int)result.Status, "Trang demo chưa khả dụng cho tài khoản này; hãy mở Hồ sơ cá nhân hoặc dùng tài khoản demo đã cấu hình.");

        foreach (var (key, type) in viewData)
        {
            if (result.Value.Data.TryGetValue(key, out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))
                ViewData[key] = value.Deserialize(type, JsonOptions);
        }

        var model = result.Value.Model.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
            ? default
            : result.Value.Model.Deserialize<T>(JsonOptions);
        return View(action, model);
    }
}
