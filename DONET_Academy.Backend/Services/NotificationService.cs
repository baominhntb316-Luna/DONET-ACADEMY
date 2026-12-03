using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Backend.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Services;

public sealed class NotificationService(ApplicationDbContext db, IHubContext<NotificationHub> hub, ILogger<NotificationService> logger) : INotificationService
{
    public async Task TaoThongBaoAsync(int maNguoiDung, string tieuDe, string noiDung)
    {
        if (string.IsNullOrWhiteSpace(tieuDe) || tieuDe.Length > 200 || string.IsNullOrWhiteSpace(noiDung) || noiDung.Length > 4000)
            throw new ArgumentException("Nội dung thông báo không hợp lệ.");
        if (!await db.NguoiDungs.AnyAsync(x => x.MaNguoiDung == maNguoiDung))
            throw new KeyNotFoundException("Người dùng không tồn tại.");
        var notice = new ThongBao { MaNguoiDung = maNguoiDung, TieuDe = tieuDe, NoiDung = noiDung };
        db.ThongBaos.Add(notice);
        await db.SaveChangesAsync();
        // Việc gửi realtime không được làm mất thông báo đã lưu.
        try { await hub.Clients.Group(NotificationHub.UserGroup(maNguoiDung)).SendAsync("NotificationReceived",
            new NotificationDto(notice.MaThongBao, notice.TieuDe, notice.NoiDung, notice.LinkLienKet, notice.NgayGui, notice.DaDoc)); }
        catch (Exception ex) { logger.LogWarning(ex, "Notification persisted; realtime delivery failed."); }
    }
}
