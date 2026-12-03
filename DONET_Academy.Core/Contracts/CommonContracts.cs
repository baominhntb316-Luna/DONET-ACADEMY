namespace DONET_Academy.Core.Contracts;

/// <summary>
/// Kết quả phân trang chuẩn dùng chung cho mọi API danh sách (TV1–TV5).
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

/// <summary>
/// Phản hồi thông điệp ngắn chuẩn hóa từ Backend API.
/// </summary>
public sealed record ApiMessageDto(string Message);

/// <summary>
/// Phản hồi lỗi chuẩn hóa (không chứa stack trace) để BackendApiClient hiển thị an toàn cho người dùng.
/// </summary>
public sealed record ApiErrorDto(
    string Message,
    string? Code = null,
    Dictionary<string, string[]>? Errors = null);

/// <summary>
/// Trạng thái hoạt động của Backend Host (GET /api/health).
/// </summary>
public sealed record HealthStatusDto(
    string Status,
    string Environment,
    string DatabaseMode,
    DateTime UtcNow);
