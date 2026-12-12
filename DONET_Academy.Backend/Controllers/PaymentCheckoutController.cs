using System.ComponentModel.DataAnnotations;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/payment"), Authorize(Roles = Tv1Roles.Student)]
public sealed class PaymentCheckoutController(
    IPaymentCheckoutService checkout,
    ICurrentUserService current) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(
        [FromQuery, Required] string orderType,
        [FromQuery] int? itemId,
        [FromQuery] decimal? topupAmount,
        CancellationToken ct = default)
    {
        var summary = await checkout.GetCheckoutSummaryAsync(
            current.GetCurrentUserId(),
            current.GetCurrentStudentId(),
            orderType,
            itemId,
            topupAmount,
            ct);

        return summary == null
            ? BadRequest(new { message = "Thông tin đơn thanh toán không hợp lệ hoặc không tồn tại." })
            : Ok(summary);
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(CreateCheckoutRequest request, CancellationToken ct = default)
    {
        var result = await checkout.CreateCheckoutAsync(
            current.GetCurrentUserId(),
            current.GetCurrentStudentId(),
            request,
            ct);

        if (result.IsConflict) return Conflict(result);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("session/{code}")]
    public async Task<IActionResult> Session(string code, CancellationToken ct = default)
    {
        var session = await checkout.GetSessionAsync(current.GetCurrentUserId(), code, ct);
        return session == null ? NotFound(new { message = "Không tìm thấy phiên thanh toán." }) : Ok(session);
    }

    [HttpPost("demo-confirm")]
    public async Task<IActionResult> ConfirmDemo(ConfirmCheckoutDemoRequest request, CancellationToken ct = default)
    {
        var result = await checkout.ConfirmDemoAsync(
            current.GetCurrentUserId(),
            current.GetCurrentStudentId(),
            request,
            ct);

        if (result.IsConflict) return Conflict(result);
        return Ok(result);
    }
}
