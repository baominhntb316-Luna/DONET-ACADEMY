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
    private Task<bool> IsRecipient(int assignment,int student) => db.Set<AssignmentRecipient>().AnyAsync(x=>x.AssignmentId==assignment && x.StudentId==student);

    [HttpGet("roster"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Roster()
    {
        if (!Admin)
        {
            var owner = Owner;
            var isApproved = owner.HasValue && await db.HoSoGiaoViens.AnyAsync(x => x.MaHoSoGiaoVien == owner.Value && x.TrangThaiDuyet == DONET_Academy.Core.Enums.TrangThaiHoSoGiaoVien.DaDuyet);
            if (!isApproved) return Forbid();
        }
        return Ok(new {
            students=await db.HoSoHocSinhs.Select(x=>new {id=x.MaHoSoHocSinh,name=x.NguoiDung!.HoTen}).ToListAsync(),
            teachers=await db.HoSoGiaoViens.Select(x=>new {id=x.MaHoSoGiaoVien,name=x.NguoiDung!.HoTen}).ToListAsync()});
    }

    [HttpPost("assignments"), HttpPut("assignments/{id:int}"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Assign(AssignmentInput input,int? id=null)
    {
        var teacher=Admin ? input.TeacherId : Owner;
        if(teacher==null || !await teachers.CanTeachAsync(teacher.Value,input.SubjectId)) return BadRequest("Giáo viên chưa được duyệt môn này.");
        if(input.Due<=DateTimeOffset.UtcNow || string.IsNullOrWhiteSpace(input.Title) || input.Title.Length>200 ||
            input.Students.Length==0 || await db.HoSoHocSinhs.CountAsync(x=>input.Students.Contains(x.MaHoSoHocSinh))!=input.Students.Length)
            return BadRequest();
        var row=id.HasValue ? await db.BaiTapGiaos.FindAsync(id.Value) : new BaiTapGiao();
        if(row==null || (id.HasValue && !Admin && row.MaHoSoGiaoVien!=Owner)) return NotFound();
        if (id.HasValue && input.Revision != row.Revision) return StaleEditor("Bài giao");
        if (id.HasValue && input.PreviousExamId != row.MaBoDe)
            return Conflict(new { message = "Loại bài hoặc đề đã thay đổi. Hãy mở lại bài giao trước khi lưu." });
        string? paper = null;
        if (input.ExamId.HasValue)
        {
            if (id.HasValue && row.MaBoDe == input.ExamId && row.AssignedPaper != null)
            {
                if (row.MaMonHoc != input.SubjectId) return BadRequest("Môn học phải khớp với đề đã giao.");
                paper = row.AssignedPaper;
            }
            else
            {
                paper = await db.BoDes.Where(x => x.MaBoDe == input.ExamId && x.DaXuatBan &&
                    x.MaMonHoc == input.SubjectId && (Admin || x.OwnerTeacherId == teacher))
                    .Select(x => x.PublishedPaper).SingleOrDefaultAsync();
                if (paper == null) return BadRequest();
            }
        }
        if(id.HasValue)
        {
            if(await db.BaiLams.AnyAsync(x=>x.AssignmentId==id) || await db.NopBaiTaps.AnyAsync(x=>x.MaBaiTapGiao==id))
                return Conflict("Bài đã có lượt làm hoặc bài nộp.");
            var recipients=await db.Set<AssignmentRecipient>().Where(x=>x.AssignmentId==id).ToListAsync();
            row.Revision++;
            db.RemoveRange(recipients);
            await db.SaveChangesAsync();
        }
        else db.BaiTapGiaos.Add(row);
        row.MaHoSoGiaoVien=teacher.Value;
        row.MaMonHoc=input.SubjectId;
        row.MaBoDe=input.ExamId;
        row.AssignedPaper=paper;
        row.TieuDe=input.Title.Trim();
        row.GhiChu=input.Instructions;
        row.HanNop=input.Due.UtcDateTime;
        await db.SaveChangesAsync();
        db.AddRange(input.Students.Select(s=>new AssignmentRecipient {AssignmentId=row.MaBaiTapGiao,StudentId=s}));
        await db.SaveChangesAsync(); return Ok(new {id=row.MaBaiTapGiao, row.Revision});
    }

    [HttpGet("assignments")]
    public async Task<IActionResult> Assignments()
    {
        var rows=db.BaiTapGiaos.AsQueryable();
        int? student=null;
        if(User.IsInRole("HocSinh"))
        {
            student=Student;
            rows=rows.Where(a=>db.Set<AssignmentRecipient>().Any(r=>r.AssignmentId==a.MaBaiTapGiao && r.StudentId==student));
        }
        else if(!Admin) { var owner=Owner; rows=rows.Where(a=>a.MaHoSoGiaoVien==owner); }
        return Ok(await rows.OrderByDescending(a=>a.MaBaiTapGiao).Select(a=>new {id=a.MaBaiTapGiao,title=a.TieuDe,
            instructions=a.GhiChu,due=a.HanNop,examId=a.MaBoDe,subjectId=a.MaMonHoc,teacherId=a.MaHoSoGiaoVien,a.Revision,
            hasStarted=student==null && db.BaiLams.Any(b=>b.AssignmentId==a.MaBaiTapGiao),
            recipients=db.Set<AssignmentRecipient>().Where(r=>r.AssignmentId==a.MaBaiTapGiao && (student==null || r.StudentId==student)).Select(r=>r.StudentId).ToList(),
            attemptId=db.BaiLams.Where(b=>b.AssignmentId==a.MaBaiTapGiao && b.MaHoSoHocSinh==student && b.DaNop).Select(b=>(int?)b.MaBaiLam).FirstOrDefault(),
            submissions=a.NopBaiTaps.Where(s=>student==null || s.MaHoSoHocSinh==student).Select(s=>new {
                id=s.MaNopBaiTap,student=s.HoSoHocSinh!.NguoiDung!.HoTen,essay=s.Essay,attemptId=s.MaBaiLam,
                score=s.DiemSo,comment=s.NhanXetGiaoVien,s.Revision,s.NgayNop})}).ToListAsync());
    }

    [HttpPost("assignments/{id:int}/submissions"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> SubmitTask(int id,HandIn input)
    {
        var student=Student;
        if(!await IsRecipient(id,student)) return NotFound();
        var existing=await db.NopBaiTaps.FirstOrDefaultAsync(x=>x.MaBaiTapGiao==id && x.MaHoSoHocSinh==student);
        if(existing!=null)
        {
            var sameEssay = string.Equals(existing.Essay?.Trim() ?? "", input.Essay?.Trim() ?? "", StringComparison.Ordinal);
            if(existing.MaBaiLam != input.AttemptId || !sameEssay)
                return Conflict(new { message = "Bài tập đã nhận một bài nộp khác. Nội dung vừa gửi chưa được ghi nhận." });
            return Ok(new {id=existing.MaNopBaiTap});
        }
        var task=await db.BaiTapGiaos.FindAsync(id);
        var now=Tv3WriteFilter.ReceivedUtc(HttpContext);
        if(task==null) return NotFound();
        if(task.HanNop<now) return Conflict("Đã qua hạn nộp.");
        if(task.MaBoDe!=null)
        {
            if(!string.IsNullOrWhiteSpace(input.Essay) || !await db.BaiLams.AnyAsync(x=>x.MaBaiLam==input.AttemptId &&
                x.MaHoSoHocSinh==student && x.AssignmentId==id && x.MaBoDe==task.MaBoDe && x.DaNop)) return BadRequest();
        }
        else if(input.AttemptId!=null || string.IsNullOrWhiteSpace(input.Essay) || input.Essay.Length>20000) return BadRequest();
        var row=new NopBaiTap {MaBaiTapGiao=id,MaHoSoHocSinh=student,MaBaiLam=input.AttemptId,Essay=input.Essay?.Trim(),NgayNop=now};
        db.NopBaiTaps.Add(row);
        await missions.RecordAsync(student, MissionProgressService.Assignment, id, now);
        await db.SaveChangesAsync(); return Ok(new {id=row.MaNopBaiTap});
    }

    [HttpPut("submissions/{id:int}/grade"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Grade(int id,GradeInput input)
    {
        var row=await db.NopBaiTaps.Include(x=>x.BaiTapGiao).FirstOrDefaultAsync(x=>x.MaNopBaiTap==id);
        if(row==null || (!Admin && row.BaiTapGiao?.MaHoSoGiaoVien!=Owner)) return NotFound();
        if(!Admin && (row.BaiTapGiao==null || !Owner.HasValue || !await teachers.CanTeachAsync(Owner.Value, row.BaiTapGiao.MaMonHoc))) return Forbid();
        var comment = input.Comment ?? string.Empty;
        if(input.Score is <0 or >10 || comment.Length>500) return BadRequest();
        if(row.Revision!=input.Revision) return Conflict();
        row.DiemSo=(double)input.Score; row.NhanXetGiaoVien=comment; row.Revision++;
        await db.SaveChangesAsync(); return Ok(new {id});
    }
}
