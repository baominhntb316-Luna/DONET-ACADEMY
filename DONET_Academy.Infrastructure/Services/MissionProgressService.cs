using DONET_Academy.Core.Entities;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Services;

public sealed class MissionProgressService(ApplicationDbContext db)
{
    public const string Exam = "exam";
    public const string Assignment = "assignment";
    public const string Lesson = "lesson";
    public const string Ai = "ai";

    public static DateTime VietnameseDay(DateTime utc) => utc.AddHours(7).Date;

    // The caller saves progress and the originating submission in one transaction.
    public async Task RecordAsync(int student, string condition, int source, DateTime utc)
    {
        var day = VietnameseDay(utc);
        var contributions = db.Set<MissionContribution>();
        var pending = await db.NhiemVuNgays
            .Where(m => m.NgayApDung == day && m.Condition == condition)
            .Where(m => !m.TienDoNhiemVus.Any(p => p.MaHoSoHocSinh == student && p.DaHoanThanh))
            .Where(m => !contributions.Any(e => e.StudentId == student &&
                e.MissionId == m.MaNhiemVuNgay && e.SourceId == source))
            .Select(m => new { Id = m.MaNhiemVuNgay, Target = m.SoLuongYeuCau })
            .ToListAsync();
        if (pending.Count == 0) return;

        var missionIds = pending.Select(m => m.Id).ToArray();
        var progressByMission = await db.TienDoNhiemVus
            .Where(p => p.MaHoSoHocSinh == student && missionIds.Contains(p.MaNhiemVuNgay))
            .ToDictionaryAsync(p => p.MaNhiemVuNgay);
        foreach (var mission in pending)
        {
            if (!progressByMission.TryGetValue(mission.Id, out var progress))
            {
                progress = new TienDoNhiemVu { MaNhiemVuNgay = mission.Id, MaHoSoHocSinh = student };
                db.TienDoNhiemVus.Add(progress);
            }
            contributions.Add(new MissionContribution { StudentId = student, MissionId = mission.Id, SourceId = source });
            progress.TienDoHienTai++;
            progress.DaHoanThanh = progress.TienDoHienTai >= mission.Target;
        }
    }
}
