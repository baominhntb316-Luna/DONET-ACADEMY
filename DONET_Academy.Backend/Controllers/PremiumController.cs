using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/premium")]
public sealed class PremiumController(ApplicationDbContext db, ICurrentUserService current, PremiumService premium) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Packages() => Ok(await db.GoiPremiums.OrderBy(x=>x.GiaThang).Select(x => new PremiumDto(x.MaGoiPremium,x.TenGoi,x.GiaThang,x.SoNgay,x.MoTa,x.UuDai)).ToListAsync());

    [HttpGet("me"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await premium.GetPremiumStatusAsync(current.GetCurrentStudentId(), ct);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("purchase"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Purchase(PremiumPurchaseRequest request, CancellationToken ct)
    {
        try
        {
            var result = await premium.PurchasePremiumAsync(current.GetCurrentStudentId(), request, ct);
            return result == null ? NotFound() : Ok(result);
        }
        catch (PremiumWalletException ex) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { message = "Ví hoặc hồ sơ vừa thay đổi. Thử lại cùng mã yêu cầu." }); }
        catch (Exception ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 1205 } or Npgsql.PostgresException { SqlState: "40001" or "40P01" })
        { return Conflict(new { message = "Giao dịch đồng thời. Thử lại cùng mã yêu cầu." }); }
    }

    [HttpPost("cancel"), Authorize(Roles = Tv1Roles.Student)]
    public async Task<IActionResult> Cancel(CancelPremiumRequest request, CancellationToken ct)
    {
        try
        {
            return await premium.CancelPremiumAsync(current.GetCurrentStudentId(), request, ct) ? NoContent() : NotFound();
        }
        catch (PremiumWalletException ex) { return Conflict(new { message = ex.Message }); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { message = "Gói vừa thay đổi. Hãy tải lại trang." }); }
        catch (Exception ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 1205 } or Npgsql.PostgresException { SqlState: "40001" or "40P01" })
        { return Conflict(new { message = "Giao dịch đồng thời. Hãy tải lại trang." }); }
    }

    [HttpPost("packages"), Authorize(Roles = Tv1Roles.Admin)]
    public async Task<IActionResult> CreatePackage(PremiumPackageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TenGoi) || request.GiaVND != decimal.Truncate(request.GiaVND)) return BadRequest();
        var row = new GoiPremium { TenGoi=request.TenGoi.Trim(), GiaThang=request.GiaVND, SoNgay=request.SoNgay, MoTa=request.MoTa, UuDai=request.UuDai };
        db.GoiPremiums.Add(row);
        await db.SaveChangesAsync();
        return StatusCode(201,new { row.MaGoiPremium });
    }
    [HttpPut("packages/{id:int}"), Authorize(Roles = Tv1Roles.Admin)]
    public async Task<IActionResult> UpdatePackage(int id, PremiumPackageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TenGoi) || request.GiaVND != decimal.Truncate(request.GiaVND)) return BadRequest();
        var row=await db.GoiPremiums.FindAsync(id);
        if(row==null) return NotFound();
        row.TenGoi=request.TenGoi.Trim(); row.GiaThang=request.GiaVND; row.SoNgay=request.SoNgay; row.MoTa=request.MoTa; row.UuDai=request.UuDai;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
