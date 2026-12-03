using DONET_Academy.Core.Contracts.Tv3;
using System.Text.Json;
using DONET_Academy.Core.Entities;
using DONET_Academy.Infrastructure.Data;

namespace DONET_Academy.Infrastructure.Services;

public sealed class AttemptCompletion(ApplicationDbContext db, MissionProgressService missions)
{
    public async Task<bool> FinishAsync(BaiLam row, Selection[] answers, DateTime now)
    {
        var id = row.MaBaiLam;
        var student = row.MaHoSoHocSinh;
        var grade = ExamGrader.Grade(JsonSerializer.Deserialize<Paper>(row.Paper!)!, answers);
        if (grade == null) return false;
        foreach (var detail in grade.Details) row.ChiTietBaiLams.Add(detail);
        row.SoCauDung = grade.CorrectCount;
        row.TongDiem = grade.Score;
        row.DaNop=true; row.ThoiGianNop=now; row.DraftAnswers=null;
        // Practice counts once per paper. Negative attempt IDs distinguish assigned work.
        var missionSource = row.AssignmentId.HasValue ? -id : row.MaBoDe;
        await missions.RecordAsync(student, MissionProgressService.Exam, missionSource, now);
        if (row.AssignmentId is int assignment)
        {
            db.NopBaiTaps.Add(new NopBaiTap { MaBaiTapGiao=assignment, MaHoSoHocSinh=student, MaBaiLam=id, NgayNop=now });
            await missions.RecordAsync(student, MissionProgressService.Assignment, assignment, now);
        }
        await db.SaveChangesAsync(); return true;
    }

}
