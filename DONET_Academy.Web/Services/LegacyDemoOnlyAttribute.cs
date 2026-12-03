namespace DONET_Academy.Web.Services;

/// <summary>
/// Đánh dấu một MVC Controller vẫn đang đọc dữ liệu mẫu tạm thời qua Backend/Demo (dành cho các module TV2–TV5 chưa chuyển xong API thật).
/// Khi hoàn thành API thật cho Controller nào, chỉ cần xóa attribute này trên chính Controller đó mà KHÔNG cần sửa Program.cs.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class LegacyDemoOnlyAttribute(string requiredRole) : Attribute
{
    public string RequiredRole { get; } = requiredRole;
}
