using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DONET_Academy.Web.Services;

/// <summary>TV2 — lấy lỗi kiểm tra dữ liệu đầu tiên (tiếng Việt, từ ErrorMessage trên DTO) để trả cho giao diện.</summary>
public static class Tv2ModelStateExtensions
{
    public static string FirstErrorOr(this ModelStateDictionary modelState, string fallback) =>
        modelState.Values.SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? fallback;
}
