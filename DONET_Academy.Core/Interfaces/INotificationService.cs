namespace DONET_Academy.Core.Interfaces;

/// <summary>
/// Hợp đồng tạo thông báo bền vững (bảng ThongBao) kết hợp đẩy realtime qua SignalR.
/// </summary>
public interface INotificationService
{
    Task TaoThongBaoAsync(int maNguoiDung, string tieuDe, string noiDung, string? linkLienKet = null);
}
