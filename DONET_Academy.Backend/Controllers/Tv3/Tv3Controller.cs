using DONET_Academy.Core.Interfaces;
using DONET_Academy.Core.Contracts.Tv3;
using DONET_Academy.Infrastructure.Services;
using System.Text.Json;
using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers.Tv3;

[Authorize, ApiController, Route("api/tv3"), TypeFilter(typeof(Tv3WriteFilter))]
public sealed partial class Tv3Controller(ApplicationDbContext db, ICurrentUserService current,
    ITeacherEligibilityService teachers, MissionProgressService missions, AttemptCompletion completion) : ControllerBase
{
    private const string Staff = "GiaoVien,Admin";
    private bool Admin => User.IsInRole("Admin");
    private int? Owner => Admin ? null : current.GetCurrentTeacherId();
    private int Student => current.GetCurrentStudentId();
    private async Task<bool> CanEdit(int? owner, int subject) => Admin ||
        (Owner == owner && await teachers.CanTeachAsync(Owner!.Value, subject));
    private static Paper ReadPaper(string json) => JsonSerializer.Deserialize<Paper>(json)!;

    [HttpGet("teaching-subjects"), Authorize(Roles="GiaoVien")]
    public async Task<IActionResult> TeachingSubjects(CancellationToken ct) =>
        Ok(await teachers.TeachingSubjectsAsync(current.GetCurrentTeacherId(), ct));

    [HttpGet("subjects")]
    public async Task<IActionResult> Subjects() => Ok(await db.MonHocs.Where(x => x.TrangThai).OrderBy(x => x.TenMonHoc)
        .Select(x => new { id=x.MaMonHoc, name=x.TenMonHoc }).ToListAsync());

    [HttpGet("questions"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Questions()
    {
        var owner = Owner;
        return Ok(await db.CauHois.Where(x => !x.Archived && (Admin || x.OwnerTeacherId == owner))
            .Select(x => new { id=x.MaCauHoi, subjectId=x.SubjectId, text=x.NoiDung, x.Revision,
                kind=x.DapAns.Count==2?"boolean":"choice", difficulty=(int)x.MucDo, image=x.HinhAnh, explanation=x.GiaiThichChiTiet, options=x.DapAns.OrderBy(a=>a.ThuTu).Select(a=>new {text=a.NoiDung,correct=a.LaDapAnDung}) }).ToListAsync());
    }

    [HttpPost("questions"), HttpPut("questions/{id:int}"), Authorize(Roles=Staff)]
    public async Task<IActionResult> SaveQuestion(QuestionInput input, int? id=null)
    {
        var size = input.Kind == "boolean" ? 2 : 4;
        if (input.Kind is not ("boolean" or "choice") ||
            (input.Kind == "boolean" && !input.Options.SequenceEqual(new[] { "Đúng", "Sai" })))
            return BadRequest("Loại câu hỏi hoặc đáp án đúng/sai không hợp lệ.");
        if (string.IsNullOrWhiteSpace(input.Text) || string.IsNullOrWhiteSpace(input.Explanation) ||
            input.Options.Length != size || input.Options.Any(string.IsNullOrWhiteSpace) ||
            input.Options.Select(s=>s.Trim()).Distinct().Count()!=size || input.Correct < 0 || input.Correct >= size)
            return BadRequest("Kiểm tra số lựa chọn và đáp án đúng.");
        if (!await db.MonHocs.AnyAsync(x=>x.MaMonHoc==input.SubjectId)) return BadRequest();
        var q = id.HasValue ? await db.CauHois.Include(x=>x.DapAns).FirstOrDefaultAsync(x=>x.MaCauHoi==id)
            : new CauHoi { OwnerTeacherId=Owner, SubjectId=input.SubjectId };
        if (q == null || q.Archived) return NotFound();
        if (!await CanEdit(q.OwnerTeacherId,input.SubjectId)) return Forbid();
        if (id.HasValue && input.Revision != q.Revision)
            return Conflict(new { message = "Câu hỏi đã thay đổi hoặc thiếu phiên bản. Hãy tải lại trước khi lưu." });
        if (q.SubjectId.HasValue && q.SubjectId!=input.SubjectId) return Conflict();
        if (id.HasValue && q.DapAns.Count != size && await QuestionWasUsed(q.MaCauHoi, input.SubjectId))
            return Conflict(new { message = "Câu đã dùng trong đề hoặc bài làm. Hãy tạo câu hỏi mới để đổi loại." });
        q.SubjectId=input.SubjectId; q.NoiDung=input.Text.Trim(); q.GiaiThichChiTiet=input.Explanation.Trim();
        if (input.Difficulty is { } difficulty)
        {
            if (!Enum.IsDefined(difficulty)) return BadRequest("Mức độ câu hỏi không hợp lệ.");
            q.MucDo = difficulty;
        }
        if (input.Image is { } image)
        {
            image = image.Trim();
            if (image.Length > 500 || (image.Length > 0 &&
                (!Uri.TryCreate(image, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)))
                return BadRequest("Ảnh cần đường dẫn HTTPS tối đa 500 ký tự.");
            q.HinhAnh = image.Length == 0 ? null : image;
        }
        if (!id.HasValue) db.CauHois.Add(q);
        var choices=q.DapAns.OrderBy(x=>x.ThuTu).ToArray();
        db.DapAns.RemoveRange(choices.Skip(size));
        for(int i=0;i<size;i++)
        {
            var option=i < choices.Length ? choices[i] : new DapAn { ThuTu=i+1 };
            option.NoiDung=input.Options[i].Trim(); option.LaDapAnDung=i==input.Correct;
            if(i >= choices.Length) q.DapAns.Add(option);
        }
        if (id.HasValue) q.Revision++;
        await db.SaveChangesAsync(); return Ok(new { id=q.MaCauHoi, q.Revision });
    }

    private async Task<bool> QuestionWasUsed(int questionId, int subjectId)
    {
        if (await db.ChiTietDes.AnyAsync(item => item.MaCauHoi == questionId) ||
            await db.ChiTietBaiLams.AnyAsync(answer => answer.MaCauHoi == questionId))
            return true;

        // Assigned papers and open attempts outlive later edits to the exam.
        var snapshots = db.BaiTapGiaos.Where(a => a.MaMonHoc == subjectId && a.AssignedPaper != null)
            .Select(a => a.AssignedPaper)
            .Union(db.BaiLams.Where(a => a.BoDe!.MaMonHoc == subjectId && a.Paper != null).Select(a => a.Paper))
            .Union(db.BoDes.Where(e => e.MaMonHoc == subjectId && e.PublishedPaper != null).Select(e => e.PublishedPaper));
        await foreach (var snapshot in snapshots.AsAsyncEnumerable())
            if (ReadPaper(snapshot!).Items.Any(item => item.Id == questionId)) return true;
        return false;
    }

    [HttpPost("questions/{id:int}/archive"), Authorize(Roles=Staff)]
    public async Task<IActionResult> ArchiveQuestion(int id, RevisionInput input)
    {
        var question = await db.CauHois.FindAsync(id);
        if (question == null) return NotFound();
        if (!Admin && (question.SubjectId is not int subject || !await CanEdit(question.OwnerTeacherId, subject)))
            return Forbid();
        if (input.Revision != question.Revision) return StaleEditor("Câu hỏi");
        if (question.Archived) return Ok(new { id });
        // Even a question removed from all current exams can be referenced in an old paper snapshot.
        question.Archived = true;
        await db.SaveChangesAsync();
        return Ok(new { id });
    }

    [HttpGet("exams")]
    public async Task<IActionResult> Exams()
    {
        var student=User.IsInRole("HocSinh");
        var owner=student ? null : Owner;
        return Ok(await db.BoDes.Where(x=>student ? x.DaXuatBan && x.PublishedPaper!=null : Admin || x.OwnerTeacherId==owner)
            .Select(x=>new { id=x.MaBoDe,title=x.TieuDe,subjectId=x.MaMonHoc,minutes=x.ThoiGianLamBaiPhut,
                published=x.PublishedPaper!=null && x.DaXuatBan, maxScore=x.DiemToiDa, x.Revision,
                items=x.ChiTietDes.OrderBy(i=>i.ThuTu).Select(i=>new {questionId=i.MaCauHoi,weight=i.DiemCau}) }).ToListAsync());
    }

    private ConflictObjectResult StaleEditor(string item) => Conflict(new {
        message = $"{item} đã thay đổi. Mở trang này ở tab mới để đối chiếu với phần bạn đang nhập."
    });

    [HttpGet("exams/{id:int}/published-paper"), Authorize(Roles=Staff)]
    public async Task<IActionResult> PublishedPaper(int id)
    {
        var owner=Owner;
        var snapshot=await db.BoDes.Where(e=>e.MaBoDe==id && e.DaXuatBan && (Admin || e.OwnerTeacherId==owner))
            .Select(e=>e.PublishedPaper).FirstOrDefaultAsync();
        return snapshot==null ? NotFound() : Ok(ReadPaper(snapshot));
    }

    [HttpPost("exams"), HttpPut("exams/{id:int}"), Authorize(Roles=Staff)]
    public async Task<IActionResult> SaveExam(ExamInput input,int? id=null)
    {
        if (decimal.Round(input.MaxScore, 2) != input.MaxScore)
            return BadRequest(new { message = "Điểm tối đa chỉ được có hai chữ số thập phân." });
        if(string.IsNullOrWhiteSpace(input.Title) || input.Title.Length>200 || input.Minutes is <1 or >1440 ||
           input.MaxScore is <=0 or >1000 || input.Items.Length>500 ||
           input.Items.Any(x=>x.Weight<=0 || x.Weight>1000) || input.Items.DistinctBy(x=>x.QuestionId).Count()!=input.Items.Length)
            return BadRequest();
        var exam=id.HasValue ? await db.BoDes.Include(x=>x.ChiTietDes).FirstOrDefaultAsync(x=>x.MaBoDe==id)
            : new BoDe { OwnerTeacherId=Owner };
        if(exam==null) return NotFound();
        if(!await CanEdit(exam.OwnerTeacherId,input.SubjectId)) return Forbid();
        if(id.HasValue && input.Revision != exam.Revision) return StaleEditor("Đề thi");
        if(id.HasValue && exam.MaMonHoc!=input.SubjectId) return Conflict();
        if(!await db.MonHocs.AnyAsync(x=>x.MaMonHoc==input.SubjectId)) return BadRequest();
        var ids=input.Items.Select(x=>x.QuestionId).ToArray();
        var owner=Owner;
        if(await db.CauHois.CountAsync(x=>ids.Contains(x.MaCauHoi) && !x.Archived && x.SubjectId==input.SubjectId && (Admin || x.OwnerTeacherId==owner))!=ids.Length) return BadRequest();
        if(id.HasValue) {
            exam.Revision++;
            db.ChiTietDes.RemoveRange(exam.ChiTietDes);
            await db.SaveChangesAsync();
        }
        else db.BoDes.Add(exam);
        exam.MaMonHoc=input.SubjectId; exam.TieuDe=input.Title.Trim(); exam.ThoiGianLamBaiPhut=input.Minutes;
        exam.SoCauHoi=ids.Length; exam.DiemToiDa=(double)input.MaxScore;
        exam.DaXuatBan=false;
        for(int i=0;i<ids.Length;i++) exam.ChiTietDes.Add(new ChiTietDe {MaCauHoi=ids[i],ThuTu=i+1,DiemCau=(double)input.Items[i].Weight});
        await db.SaveChangesAsync(); return Ok(new {id=exam.MaBoDe, exam.Revision});
    }

    [HttpPost("exams/{id:int}/publish"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Publish(int id, RevisionInput input)
    {
        var exam=await db.BoDes.Include(x=>x.ChiTietDes).ThenInclude(i=>i.CauHoi).ThenInclude(q=>q!.DapAns)
            .FirstOrDefaultAsync(x=>x.MaBoDe==id);
        if(exam==null) return NotFound();
        if(!await CanEdit(exam.OwnerTeacherId,exam.MaMonHoc)) return Forbid();
        if(input.Revision != exam.Revision) return StaleEditor("Đề thi");
        if(exam.ChiTietDes.Any(x=>x.CauHoi?.Archived==true)) return Conflict("Hãy thay câu đã lưu trữ trước khi xuất bản.");
        if(exam.ChiTietDes.Count==0 || exam.ChiTietDes.Any(x=>x.DiemCau<=0 || x.CauHoi?.DapAns.Count is not (2 or 4) ||
            x.CauHoi.DapAns.Count(o=>o.LaDapAnDung)!=1)) return BadRequest();
        var items=exam.ChiTietDes.OrderBy(x=>x.ThuTu).Select(x=>{
            var q=x.CauHoi!;
            return new PaperItem(q.MaCauHoi,q.NoiDung,q.DapAns.OrderBy(a=>a.ThuTu).Select(a=>new Choice(a.MaDapAn,a.NoiDung)).ToArray(),
                q.DapAns.Single(a=>a.LaDapAnDung).MaDapAn,q.GiaiThichChiTiet??"", (decimal)x.DiemCau, q.HinhAnh);
        }).ToArray();
        exam.PublishedPaper=JsonSerializer.Serialize(new Paper(exam.TieuDe,exam.ThoiGianLamBaiPhut,(decimal)exam.DiemToiDa,items));
        exam.DaXuatBan=true;
        exam.Revision++;
        await db.SaveChangesAsync(); return Ok(new {id, exam.Revision});
    }
}
