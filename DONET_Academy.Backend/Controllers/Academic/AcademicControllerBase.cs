using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Academic;

/// <summary>Chuyển ServiceResult thành HTTP response chuẩn (lỗi → ApiErrorDto, không lộ stack trace).</summary>
public abstract class AcademicControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(ServiceResult<T> res) =>
        res.Success
            ? StatusCode(res.StatusCode, res.Data)
            : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));

    /// <summary>Dùng cho thao tác chỉ cần thông điệp (chọn/bỏ chọn/xóa...).</summary>
    protected IActionResult FromMessage<T>(ServiceResult<T> res) =>
        res.Success
            ? StatusCode(res.StatusCode, new ApiMessageDto(res.Message))
            : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
}
