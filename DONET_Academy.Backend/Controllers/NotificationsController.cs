using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/notifications"), Authorize]
public sealed class NotificationsController(ApplicationDbContext db, ICurrentUserService current) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await db.ThongBaos.Where(x => x.MaNguoiDung == current.GetCurrentUserId()).OrderByDescending(x => x.NgayGui).Take(100)
        .Select(x => new NotificationDto(x.MaThongBao, x.TieuDe, x.NoiDung, x.LinkLienKet, x.NgayGui, x.DaDoc)).ToListAsync());
    [HttpGet("unread-count")]
    public async Task<UnreadCountDto> GetUnreadCount()
    {
        int id=current.GetCurrentUserId();
        return new(await db.ThongBaos.CountAsync(x=>x.MaNguoiDung==id && !x.DaDoc));
    }
    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        int id=current.GetCurrentUserId();
        var rows=await db.ThongBaos.Where(x=>x.MaNguoiDung==id && !x.DaDoc).ToListAsync();
        foreach(var row in rows) row.DaDoc=true;
        await db.SaveChangesAsync();
        return NoContent();
    }
    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> Read(int id)
    {
        var owner = current.GetCurrentUserId();
        var row = await db.ThongBaos.SingleOrDefaultAsync(x => x.MaThongBao == id && x.MaNguoiDung == owner);
        if (row == null) return NotFound();
        row.DaDoc = true; await db.SaveChangesAsync(); return NoContent();
    }
}
