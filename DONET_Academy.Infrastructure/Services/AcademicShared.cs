using DONET_Academy.Core.Entities;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>Tiện ích dùng chung nội bộ cho các service TV2.</summary>
internal static class AcademicShared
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

    /// <summary>
    /// Báo tiến độ nhiệm vụ ngày cho TV3 (MissionProgressService chỉ đánh dấu thay đổi, người gọi tự SaveChanges).
    /// Nhiệm vụ là phần phụ: lỗi ở đây chỉ ghi log và bỏ các thay đổi nhiệm vụ, không làm hỏng luồng chính.
    /// </summary>
    public static async Task TryRecordMissionAsync(ApplicationDbContext db, MissionProgressService missions, ILogger logger,
        int maHoSoHocSinh, string condition, int sourceId)
    {
        try
        {
            await missions.RecordAsync(maHoSoHocSinh, condition, sourceId, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không ghi được tiến độ nhiệm vụ '{Condition}' cho HS #{HocSinh}", condition, maHoSoHocSinh);
            foreach (var entry in db.ChangeTracker.Entries()
                         .Where(e => e.Entity is TienDoNhiemVu or MissionContribution).ToList())
                entry.State = EntityState.Detached;
        }
    }

    public static int Percent(int done, int total) =>
        total <= 0 ? 0 : (int)Math.Round(100.0 * Math.Min(done, total) / total, MidpointRounding.AwayFromZero);
}
