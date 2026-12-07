using DONET_Academy.Core.Contracts.Tv3;
using DONET_Academy.Infrastructure.Services;
using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers.Tv3;

public sealed partial class Tv3Controller
{
    private sealed record MissionCondition(string Id, string Name);
    private static readonly MissionCondition[] MissionConditions =
    [
        new(MissionProgressService.Exam, "Hoàn thành đề"),
        new(MissionProgressService.Assignment, "Nộp bài tập"),
        new(MissionProgressService.Lesson, "Hoàn thành bài học"),
        new(MissionProgressService.Ai, "Hỏi AI và nhận câu trả lời")
    ];

    [HttpGet("settings"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Settings() => Ok(new {
        conditions = MissionConditions,
        templates=await db.MauNhiemVus.Select(x=>new {id=x.MaMauNhiemVu,name=x.TenNhiemVu,x.Condition,reward=x.PhanThuongXP,x.Target,defaultTarget=x.Target}).ToListAsync(),
        levels=await db.CapDos.OrderBy(x=>x.DiemXPToiThieu).Select(x=>new {id=x.MaCapDo,name=x.TenCapDo,threshold=x.DiemXPToiThieu}).ToListAsync(),
        daily=await db.NhiemVuNgays.Where(x=>x.Condition!=null).Select(x=>new {id=x.MaNhiemVuNgay,name=x.ScheduledName??x.MauNhiemVu!.TenNhiemVu,day=x.NgayApDung,target=x.SoLuongYeuCau,x.Reward,
            progress=x.TienDoNhiemVus.Select(p=>new {student=p.HoSoHocSinh!.NguoiDung!.HoTen,count=p.TienDoHienTai,claimed=p.DaNhanThuong})}).ToListAsync()});

    [HttpPost("templates"), HttpPut("templates/{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Template(TemplateInput input,int? id=null)
    {
        // Older TV3 clients send defaultTarget. Both names refer to one persisted target.
        if (input.Target.HasValue && input.DefaultTarget.HasValue && input.Target != input.DefaultTarget)
            return BadRequest(new { message = "Hai giá trị mục tiêu của mẫu không khớp." });
        var target = input.Target ?? input.DefaultTarget;
        if (target is < 1)
            return BadRequest(new { message = "Số lần cần hoàn thành của mẫu phải là số nguyên dương." });
        if(!MissionConditions.Any(c => c.Id == input.Condition) || string.IsNullOrWhiteSpace(input.Name) ||
            input.Name.Length>150 || input.Reward is <1 or >100000) return BadRequest();
        var row=id.HasValue ? await db.MauNhiemVus.FindAsync(id.Value) : new MauNhiemVu();
        if(row==null) return NotFound();
        if(!id.HasValue) db.Add(row);
        if(id.HasValue && row.TenNhiemVu!=input.Name)
        {
            var legacy=await db.NhiemVuNgays.Where(x=>x.MaMauNhiemVu==id && x.ScheduledName==null).ToListAsync();
            foreach(var daily in legacy) daily.ScheduledName=row.TenNhiemVu;
        }
        row.TenNhiemVu=input.Name; row.Condition=input.Condition; row.PhanThuongXP=input.Reward;
        if (target.HasValue) row.Target = target.Value;
        await db.SaveChangesAsync();
        return Ok(new {id=row.MaMauNhiemVu,name=row.TenNhiemVu,row.Condition,reward=row.PhanThuongXP,row.Target,defaultTarget=row.Target});
    }

    [HttpPost("daily"), Authorize(Roles="Admin")]
    public async Task<IActionResult> ScheduleMission(DailyInput input)
    {
        if(input.Day < DateOnly.FromDateTime(MissionProgressService.VietnameseDay(DateTime.UtcNow)))
            return BadRequest(new { message = "Chọn hôm nay hoặc một ngày sau hôm nay theo giờ Việt Nam." });
        var template=await db.MauNhiemVus.FindAsync(input.TemplateId);
        if(template?.Condition==null) return BadRequest();
        if (input.Target is < 1)
            return BadRequest(new { message = "Số lần cần hoàn thành trong ngày phải là số nguyên dương." });
        var day=input.Day.ToDateTime(TimeOnly.MinValue);
        if(await db.NhiemVuNgays.AnyAsync(x=>x.MaMauNhiemVu==input.TemplateId && x.NgayApDung==day)) return Conflict();
        var row=new NhiemVuNgay {MaMauNhiemVu=input.TemplateId,NgayApDung=day,SoLuongYeuCau=input.Target ?? template.Target,
            ScheduledName=template.TenNhiemVu,Condition=template.Condition,Reward=template.PhanThuongXP};
        db.Add(row); await db.SaveChangesAsync(); return Ok(new {id=row.MaNhiemVuNgay});
    }

    [HttpPost("levels"), HttpPut("levels/{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Level(LevelInput input,int? id=null)
    {
        if(string.IsNullOrWhiteSpace(input.Name) || input.Name.Length>50 || input.Threshold<0 ||
            await db.CapDos.AnyAsync(x=>x.MaCapDo!=id && x.DiemXPToiThieu==input.Threshold)) return BadRequest();
        var row=id.HasValue ? await db.CapDos.FindAsync(id.Value) : new CapDo();
        if(row==null) return NotFound();
        if(!id.HasValue) db.Add(row);
        var thresholdChanged=!id.HasValue || row.DiemXPToiThieu!=input.Threshold;
        row.TenCapDo=input.Name; row.DiemXPToiThieu=input.Threshold;
        await db.SaveChangesAsync();
        if(thresholdChanged) await RefreshStudentLevels();
        return Ok(new {id=row.MaCapDo});
    }

    private async Task RefreshStudentLevels()
    {
        var changed = db.HoSoHocSinhs.Select(student => new {
            Student = student,
            LevelId = db.CapDos.Where(level => level.DiemXPToiThieu <= student.DiemXP)
                .OrderByDescending(level => level.DiemXPToiThieu)
                .Select(level => (int?)level.MaCapDo).FirstOrDefault()
        }).Where(x => x.Student.MaCapDo != x.LevelId);
        if (db.Database.IsRelational())
        {
            await changed.ExecuteUpdateAsync(set => set.SetProperty(x => x.Student.MaCapDo, x => x.LevelId));
            return;
        }
        foreach (var entry in await changed.ToListAsync()) entry.Student.MaCapDo = entry.LevelId;
        await db.SaveChangesAsync();
    }

    [HttpGet("me/missions"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> Missions()
    {
        var student=Student;
        var profile=await db.HoSoHocSinhs.Include(x=>x.CapDo).SingleAsync(x=>x.MaHoSoHocSinh==student);
        var day=MissionProgressService.VietnameseDay(DateTime.UtcNow);
        var rows=await db.NhiemVuNgays.Where(x=>x.Condition!=null && (x.NgayApDung==day ||
            x.TienDoNhiemVus.Any(p=>p.MaHoSoHocSinh==student))).OrderByDescending(x=>x.NgayApDung)
            .Select(x=>new {id=x.MaNhiemVuNgay,name=x.ScheduledName??x.MauNhiemVu!.TenNhiemVu,day=x.NgayApDung,pastDay=x.NgayApDung<day,target=x.SoLuongYeuCau,x.Reward,
                count=x.TienDoNhiemVus.Where(p=>p.MaHoSoHocSinh==student).Select(p=>p.TienDoHienTai).FirstOrDefault(),
                claimed=x.TienDoNhiemVus.Any(p=>p.MaHoSoHocSinh==student && p.DaNhanThuong)}).ToListAsync();
        return Ok(new {xp=profile.DiemXP,level=profile.CapDo?.TenCapDo,missions=rows});
    }

    [HttpPost("me/missions/{id:int}/claim"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> Claim(int id)
    {
        var student=Student;
        var progress=await db.TienDoNhiemVus.Include(x=>x.NhiemVuNgay).FirstOrDefaultAsync(x=>x.MaNhiemVuNgay==id && x.MaHoSoHocSinh==student && x.NhiemVuNgay!.Condition!=null);
        if(progress==null || !progress.DaHoanThanh) return Conflict();
        var profile=await db.HoSoHocSinhs.FindAsync(student);
        if(!progress.DaNhanThuong)
        {
            progress.DaNhanThuong=true;
            profile!.DiemXP=checked(profile.DiemXP+progress.NhiemVuNgay!.Reward);
            profile.MaCapDo=await db.CapDos.Where(x=>x.DiemXPToiThieu<=profile.DiemXP).OrderByDescending(x=>x.DiemXPToiThieu).Select(x=>(int?)x.MaCapDo).FirstOrDefaultAsync();
            await db.SaveChangesAsync();
        }
        return Ok(new {xp=profile!.DiemXP,levelId=profile.MaCapDo});
    }
}
