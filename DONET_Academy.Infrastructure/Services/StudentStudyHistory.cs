using DONET_Academy.Core.Contracts;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Services;

public static class StudentStudyHistory
{
    // Like daily missions, the academy counts calendar days in Vietnam (UTC+7).
    public static async Task<StudyHistoryDto> ReadAsync(ApplicationDbContext db, int student, CancellationToken ct)
    {
        var lessons = db.TienDoBaiHocs.Where(x => x.MaHoSoHocSinh == student && x.DaHoanThanh)
            .Select(x => (x.NgayHoanThanhLanDau ?? x.NgayCapNhat).AddHours(7).Date);
        var exams = db.BaiLams.Where(x => x.MaHoSoHocSinh == student && x.DaNop && x.ThoiGianNop != null && !x.Expired)
            .Select(x => x.ThoiGianNop!.Value.AddHours(7).Date);
        var assignments = db.NopBaiTaps.Where(x => x.MaHoSoHocSinh == student)
            .Select(x => x.NgayNop.AddHours(7).Date);
        var dates = await lessons.Union(exams).Union(assignments).OrderByDescending(day => day).ToListAsync(ct);
        var days = dates.Select(DateOnly.FromDateTime).ToArray();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var streak = 0;
        if (days.Length > 0 && (days[0] == today || days[0] == today.AddDays(-1)))
        {
            while (streak < days.Length && days[streak] == days[0].AddDays(-streak))
                streak++;
        }
        var grade = await db.HoSoHocSinhs.Where(x => x.MaHoSoHocSinh == student)
            .Select(x => x.KhoiLop == null ? null : x.KhoiLop.TenKhoi).SingleAsync(ct);
        return new StudyHistoryDto(grade, days, streak);
    }
}
