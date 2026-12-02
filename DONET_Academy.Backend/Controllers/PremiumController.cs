using System.Data;
using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/premium")]
public sealed class PremiumController(ApplicationDbContext db, ICurrentUserService current, IServiceProvider services) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Packages() => Ok(await db.GoiPremiums.Select(x => new PremiumDto(x.MaGoiPremium,x.TenGoi,x.GiaThang,x.SoNgay,x.MoTa,x.UuDai)).ToListAsync());
    [HttpGet("me"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Me()
    {
        var row = await db.HoSoHocSinhs.FindAsync(current.GetCurrentStudentId());
        return row == null ? NotFound() : Ok(new { row.MaGoiPremium, row.NgayHetHanPremium, active = row.NgayHetHanPremium > DateTime.UtcNow });
    }
    [HttpPost("purchase"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Purchase(PremiumPurchaseRequest request, CancellationToken ct)
    {
        if (request.RequestId == Guid.Empty) return BadRequest("Thiếu mã yêu cầu.");
        var wallet = services.GetService<IPremiumWalletService>();
        if (wallet == null || !db.Database.IsRelational()) return StatusCode(503, new { message = "Chờ tích hợp dịch vụ ví TV5; không trừ tiền hoặc kích hoạt giả." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await db.GoiPremiums.FindAsync([request.PackageId], ct);
        var student = await db.HoSoHocSinhs.FindAsync([current.GetCurrentStudentId()], ct);
        if (package == null || student == null) return NotFound();
        if (package.GiaThang <= 0 || package.SoNgay <= 0 || package.SoNgay > 3660) return Conflict("Gói không hợp lệ.");
        var applied = await wallet.TruTienMuaPremiumAsync(student.MaHoSoHocSinh, package.MaGoiPremium, package.GiaThang, request.RequestId, ct);
        if (applied)
        {
            var now = DateTime.UtcNow;
            student.MaGoiPremium = package.MaGoiPremium;
            student.NgayHetHanPremium = (student.NgayHetHanPremium > now ? student.NgayHetHanPremium.Value : now).AddDays(package.SoNgay);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Ok(new { student.NgayHetHanPremium, replayed = !applied });
    }
}
