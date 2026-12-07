using DONET_Academy.Core.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Tv2;

/// <summary>Chuyển Tv2ServiceResult thành HTTP response chuẩn (lỗi → ApiErrorDto, không lộ stack trace).</summary>
public abstract class Tv2ControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(Tv2ServiceResult<T> res) =>
        res.Success
            ? StatusCode(res.StatusCode, res.Data)
            : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));

    /// <summary>Dùng cho thao tác chỉ cần thông điệp (chọn/bỏ chọn/xóa...).</summary>
    protected IActionResult FromMessage<T>(Tv2ServiceResult<T> res) =>
        res.Success
            ? StatusCode(res.StatusCode, new ApiMessageDto(res.Message))
            : StatusCode(res.StatusCode, new ApiErrorDto(res.Message));
}
