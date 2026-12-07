namespace DONET_Academy.Web.Services;

/// <summary>
/// Lớp tương thích ngược cho các Controller TV1 hiện tại; toàn bộ thành viên mới nên inject trực tiếp BackendApiClient.
/// </summary>
public sealed class IdentityApiClient(IHttpClientFactory factory, IHttpContextAccessor accessor)
    : BackendApiClient(factory, accessor);
