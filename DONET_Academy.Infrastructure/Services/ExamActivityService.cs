using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Services;

public sealed class ExamActivityService(ApplicationDbContext db) : IExamActivityService
{
    public Task<bool> DangLamBaiThiAsync(int maHoSoHocSinh, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return db.BaiLams.AnyAsync(attempt =>
            attempt.MaHoSoHocSinh == maHoSoHocSinh && attempt.Paper != null &&
            !attempt.DaNop && !attempt.Expired && attempt.ExpiresUtc > now, ct);
    }
}
