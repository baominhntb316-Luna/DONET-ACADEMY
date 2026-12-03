using DONET_Academy.Core.Interfaces;

namespace DONET_Academy.Backend.Services;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private int Read(string claim)
    {
        if (accessor.HttpContext?.User.Identity?.IsAuthenticated != true ||
            !int.TryParse(accessor.HttpContext.User.FindFirst(claim)?.Value, out var id) || id <= 0)
            throw new UnauthorizedAccessException("Không có hồ sơ phù hợp.");
        return id;
    }

    public int GetCurrentUserId() => Read("donet:user");
    public int GetCurrentStudentId() => Read("donet:student");
    public int GetCurrentTeacherId() => Read("donet:teacher");
}
