namespace DONET_Academy.Backend.Services;

public interface INotificationService
{
    Task TaoThongBaoAsync(int maNguoiDung, string tieuDe, string noiDung);
}
