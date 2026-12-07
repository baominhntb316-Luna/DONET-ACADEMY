using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AccountService accounts, UserManager<ApplicationUser> users, AccountEmailService email, ITutoringService tutoring) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await accounts.RegisterAsync(request);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        var user=await users.FindByEmailAsync(request.Email.Trim());
        if(user!=null) await email.SendConfirmationAsync(user);
        return StatusCode(201);
    }
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var principal = await accounts.LoginAsync(request);
        if (principal == null) return Unauthorized(new { message = "Thông tin đăng nhập không hợp lệ hoặc tài khoản bị khóa." });
        return SignIn(principal, authenticationScheme: "DonetBearer");
    }
    [HttpGet("me"), Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await users.GetUserAsync(User);
        var person = user == null ? null : await accounts.LoadPersonAsync(user);
        if (person?.TaiKhoan == null) return Unauthorized();
        var primaryRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (primaryRole == null) return Unauthorized();
        return Ok(new CurrentUserDto(person.MaNguoiDung, person.MaTaiKhoan, person.HoTen, person.TaiKhoan.Email, primaryRole, person.HoSoHocSinh?.MaHoSoHocSinh, person.HoSoGiaoVien?.MaHoSoGiaoVien, person.HoSoGiaoVien?.TrangThaiDuyet == DONET_Academy.Core.Enums.TrangThaiHoSoGiaoVien.DaDuyet));
    }
    [HttpPost("change-password"), Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (request.NewPassword != request.ConfirmPassword) return BadRequest("Mật khẩu xác nhận không khớp.");
        var user = await users.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.OldPassword, request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }
    [HttpPost("resend-confirmation"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Resend(EmailRequest request)
    {
        if (!email.Enabled) return StatusCode(503,"Chưa cấu hình email.");
        var user=await users.FindByEmailAsync(request.Email);
        if(user!=null) await email.SendConfirmationAsync(user);
        return Accepted();
    }
    [HttpPost("confirm-email"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Confirm(ConfirmEmailRequest request)
    {
        var user=await users.FindByEmailAsync(request.Email);
        if(user==null) return BadRequest();
        var result=await users.ConfirmEmailAsync(user,request.Token);
        return result.Succeeded ? NoContent() : BadRequest("Liên kết không hợp lệ.");
    }
    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Forgot(EmailRequest request)
    {
        if(!email.Enabled) return StatusCode(503,"Chưa cấu hình email.");
        var user=await users.FindByEmailAsync(request.Email);
        if(user!=null) await email.SendResetAsync(user);
        return Accepted();
    }
    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Reset(ResetPasswordRequest request)
    {
        if(request.NewPassword!=request.ConfirmPassword) return BadRequest();
        var user=await users.FindByEmailAsync(request.Email);
        if(user==null || !user.EmailConfirmed) return BadRequest();
        var result=await users.ResetPasswordAsync(user,request.Token,request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest("Liên kết hoặc mật khẩu không hợp lệ.");
    }
    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var person = await accounts.LoadPersonAsync(user);
        if (person != null)
        {
            try
            {
                await tutoring.HandleUserLoggedOutAsync(person.MaNguoiDung, ct);
            }
            catch
            {
                // Đảm bảo lỗi xử lý phiên học không chặn việc đăng xuất và thu hồi token
            }
        }
        var result = await users.UpdateSecurityStampAsync(user);
        return result.Succeeded ? NoContent() : StatusCode(500);
    }
}
