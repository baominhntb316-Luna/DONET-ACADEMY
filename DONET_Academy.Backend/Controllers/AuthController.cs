using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AccountService accounts, UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await accounts.RegisterAsync(request);
        return result.Succeeded ? StatusCode(201) : BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var principal = await accounts.LoginAsync(request);
        if (principal == null) return Unauthorized(new { message = "Thông tin đăng nhập không hợp lệ hoặc tài khoản bị khóa." });
        return SignIn(principal, authenticationScheme: "Tv1Bearer");
    }
    [HttpGet("me"), Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await users.GetUserAsync(User);
        var person = user == null ? null : await accounts.LoadPersonAsync(user);
        if (person?.TaiKhoan == null) return Unauthorized();
        var roles = await users.GetRolesAsync(user!);
        return Ok(new CurrentUserDto(person.MaNguoiDung, person.MaTaiKhoan, person.HoTen, person.TaiKhoan.Email, roles.Single(), person.HoSoHocSinh?.MaHoSoHocSinh, person.HoSoGiaoVien?.MaHoSoGiaoVien, person.HoSoGiaoVien?.TrangThaiDuyet == DONET_Academy.Core.Enums.TrangThaiHoSoGiaoVien.DaDuyet));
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
    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var result = await users.UpdateSecurityStampAsync(user);
        return result.Succeeded ? NoContent() : StatusCode(500);
    }
}
