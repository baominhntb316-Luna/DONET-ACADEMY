using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>Tiện ích dùng chung nội bộ cho các service TV2.</summary>
internal static class Tv2Shared
{
    /// <summary>
    /// Ngày hiện tại theo giờ Việt Nam (UTC+7). Quota AI reset lúc 0h giờ VN, không phải 7h sáng (0h UTC).
    /// </summary>
    public static DateTime TodayVn => DateTime.UtcNow.AddHours(7).Date;

    /// <summary>
    /// Mở transaction khi dùng SQL Server và chưa có transaction bao ngoài.
    /// In-Memory không hỗ trợ transaction nên trả null (an toàn để dùng với `await using`).
    /// </summary>
    public static async Task<IDbContextTransaction?> BeginIfRelationalAsync(ApplicationDbContext db, CancellationToken ct)
    {
        if (db.Database.IsRelational() && db.Database.CurrentTransaction == null)
            return await db.Database.BeginTransactionAsync(ct);
        return null;
    }

    public static int Percent(int done, int total) =>
        total <= 0 ? 0 : (int)Math.Round(100.0 * Math.Min(done, total) / total, MidpointRounding.AwayFromZero);
}
