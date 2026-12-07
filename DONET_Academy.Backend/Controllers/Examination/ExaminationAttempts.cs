using DONET_Academy.Core.Contracts.Tv3;
using DONET_Academy.Infrastructure.Services;
using DONET_Academy.Backend.Services;
using System.Text.Json;
using DONET_Academy.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers.Examination;
public sealed partial class ExaminationController
{
    [HttpPost("exams/{id:int}/attempts"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> Start(int id,StartInput input)
    {
        var student=Student;
        var now=DateTime.UtcNow;
        string? snapshot;
        DateTime? due=null;
        if(input.AssignmentId is int assignment)
        {
            if(!await IsRecipient(assignment,student)) return NotFound();
            var task=await db.BaiTapGiaos.FindAsync(assignment);
            if(task?.MaBoDe!=id) return BadRequest();
            due=task.HanNop; snapshot=task.AssignedPaper;
        }
        else snapshot=await db.BoDes.Where(x=>x.MaBoDe==id && x.DaXuatBan).Select(x=>x.PublishedPaper).FirstOrDefaultAsync();
        var existing=await db.BaiLams.FirstOrDefaultAsync(x=>x.MaHoSoHocSinh==student && x.MaBoDe==id &&
            x.AssignmentId==input.AssignmentId && x.Paper!=null && (input.AssignmentId!=null || (!x.DaNop && !x.Expired)));
        if(existing!=null)
        {
            if(existing.DaNop || existing.ExpiresUtc>=now) return Ok(new {id=existing.MaBaiLam});
            if(existing.DraftAnswers != null)
                return await FinishAttempt(existing, ReadDraft(existing), existing.ExpiresUtc!.Value);
            existing.Expired=true; await db.SaveChangesAsync();
            if(input.AssignmentId.HasValue) return Ok(new {id=existing.MaBaiLam});
        }
        if(snapshot==null) return NotFound();
        if(due<=now) return Conflict();
        var expires=now.AddMinutes(ReadPaper(snapshot).Minutes);
        var row=new BaiLam { MaHoSoHocSinh=student,MaBoDe=id, AssignmentId=input.AssignmentId,
            Paper=snapshot, ThoiGianBatDau=now, ExpiresUtc=due<expires ? due : expires };
        db.BaiLams.Add(row); await db.SaveChangesAsync();
        return Ok(new {id=row.MaBaiLam});
    }

    private IQueryable<BaiLam> VisibleAttempts()
    {
        var rows = db.BaiLams.AsNoTracking().Where(attempt => attempt.Paper != null);
        if (Admin) return rows;
        if (User.IsInRole("HocSinh"))
        {
            var student = Student;
            return rows.Where(attempt => attempt.MaHoSoHocSinh == student);
        }
        var teacher = Owner;
        return rows.Where(attempt => db.BaiTapGiaos.Any(task =>
            task.MaBaiTapGiao == attempt.AssignmentId && task.MaHoSoGiaoVien == teacher));
    }

    [HttpGet("attempts")]
    public async Task<IActionResult> Attempts()
    {
        return Ok(await VisibleAttempts().OrderByDescending(x=>x.MaBaiLam).Select(x=>new {id=x.MaBaiLam,examId=x.MaBoDe,
            student=x.HoSoHocSinh!.NguoiDung!.HoTen,submitted=x.DaNop,hasDraft=x.DraftAnswers!=null,expired=!x.DaNop && x.ExpiresUtc<DateTime.UtcNow,score=x.TongDiem}).ToListAsync());
    }

    [HttpGet("attempts/{id:int}"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> Room(int id)
    {
        var student=Student;
        var row=await db.BaiLams.FirstOrDefaultAsync(x=>x.MaBaiLam==id && x.MaHoSoHocSinh==student && x.Paper!=null);
        if(row==null) return NotFound();
        var paper=ReadPaper(row.Paper!);
        var now=DateTime.UtcNow;
        return Ok(new {id,student,submitted=row.DaNop,expired=row.ExpiresUtc<now,serverNow=now,
            expires=DateTime.SpecifyKind(row.ExpiresUtc!.Value,DateTimeKind.Utc),paper.Title,
            row.AssignmentId,draft=ReadDraft(row),questions=paper.Items.Select(q=>new {q.Id,q.Text,q.Options,q.Image})});
    }

    private static Selection[] ReadDraft(BaiLam row) => row.DraftAnswers == null ? [] :
        JsonSerializer.Deserialize<Selection[]>(row.DraftAnswers)!;

    private Task<BaiLam?> OwnedAttempt(int id)
    {
        var student = Student;
        return db.BaiLams.SingleOrDefaultAsync(x => x.MaBaiLam == id && x.MaHoSoHocSinh == student && x.Paper != null);
    }

    private bool DraftClosed(BaiLam row) =>
        row.DaNop || row.Expired || row.ExpiresUtc < ExaminationWriteFilter.ReceivedUtc(HttpContext);

    [HttpPost("attempts/{id:int}/choice"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> SaveChoice(int id, DraftChange input)
    {
        var row = await OwnedAttempt(id);
        if (row == null) return NotFound();
        if (DraftClosed(row)) return Conflict("Lượt thi đã kết thúc.");
        var question = ReadPaper(row.Paper!).Items.FirstOrDefault(q => q.Id == input.QuestionId);
        if (question == null || !question.Options.Any(o => o.Id == input.OptionId)) return BadRequest();

        var choices = ReadDraft(row).ToDictionary(a => a.QuestionId);
        var current = choices.GetValueOrDefault(input.QuestionId)?.OptionId;
        if (current == input.OptionId) return Ok(new { id });
        if (current != input.ExpectedOptionId) return Conflict("Đáp án câu này đã thay đổi ở tab khác.");
        choices[input.QuestionId] = new Selection(input.QuestionId, input.OptionId);
        row.DraftAnswers = JsonSerializer.Serialize(choices.Values);
        await db.SaveChangesAsync();
        return Ok(new { id });
    }

    // Older clients send a list without a baseline. Preserve other saved questions.
    private static Selection[]? MergeAnswers(Selection[] draft, Selection[] answers)
    {
        var merged = draft.ToDictionary(a => a.QuestionId);
        foreach (var answer in answers)
        {
            if (merged.TryGetValue(answer.QuestionId, out var existing) && existing != answer) return null;
            merged[answer.QuestionId] = answer;
        }
        return merged.Values.ToArray();
    }

    [HttpPost("attempts/{id:int}/draft"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> SaveDraft(int id, SubmitInput input)
    {
        var row = await OwnedAttempt(id);
        if (row == null) return NotFound();
        if (DraftClosed(row)) return Conflict();
        if (ExamGrader.Grade(ReadPaper(row.Paper!), input.Answers) == null) return BadRequest();
        var merged = MergeAnswers(ReadDraft(row), input.Answers);
        if (merged == null) return Conflict("Đáp án đã thay đổi. Hãy tải lại phòng thi.");
        if (merged.Length == 0) return Ok(new { id });
        row.DraftAnswers = JsonSerializer.Serialize(merged);
        await db.SaveChangesAsync();
        return Ok(new { id });
    }

    [HttpPost("attempts/{id:int}/submit"), Authorize(Roles="HocSinh")]
    public async Task<IActionResult> Submit(int id,SubmitInput input)
    {
        var row=await OwnedAttempt(id);
        if(row==null) return NotFound();
        if(row.DaNop) return Ok(new {id,score=row.TongDiem});
        var now=ExaminationWriteFilter.ReceivedUtc(HttpContext);
        if(row.Expired || row.ExpiresUtc<now)
        {
            if(row.DraftAnswers==null) return Conflict("Lượt thi đã hết hạn.");
            return await FinishAttempt(row, ReadDraft(row), row.ExpiresUtc!.Value);
        }
        var draft = ReadDraft(row);
        if (input.ExpectedDraft != null)
        {
            if (input.Answers.Length != 0 || input.ExpectedDraft.Any(a => a == null)) return BadRequest();
            if (!draft.OrderBy(a => a.QuestionId).SequenceEqual(input.ExpectedDraft.OrderBy(a => a.QuestionId)))
                return Conflict("Đáp án đã thay đổi sau khi xác nhận. Hãy kiểm tra lại trước khi nộp.");
            return await FinishAttempt(row, draft, now);
        }
        if (draft.Length == 0) return await FinishAttempt(row, input.Answers, now);
        if (ExamGrader.Grade(ReadPaper(row.Paper!), input.Answers) == null) return BadRequest();
        var merged = MergeAnswers(draft, input.Answers);
        return merged == null ? Conflict("Đáp án đã thay đổi. Hãy tải lại phòng thi.") : await FinishAttempt(row, merged, now);
    }

    private async Task<IActionResult> FinishAttempt(BaiLam row, Selection[] answers, DateTime now)
    {
        if (!await completion.FinishAsync(row, answers, now)) return BadRequest();
        return Ok(new {id=row.MaBaiLam,score=row.TongDiem});
    }

    [HttpGet("attempts/{id:int}/result")]
    public async Task<IActionResult> Result(int id)
    {
        var row=await VisibleAttempts().Include(x=>x.ChiTietBaiLams).AsSplitQuery()
            .FirstOrDefaultAsync(x=>x.MaBaiLam==id);
        if(row==null) return NotFound();
        if(!row.DaNop) return Conflict();
        var paper=ReadPaper(row.Paper!);
        var details = row.ChiTietBaiLams.ToDictionary(detail => detail.MaCauHoi);
        var delivered = row.AssignmentId.HasValue && await db.NopBaiTaps.AnyAsync(s=>s.MaBaiLam==id);
        return Ok(new {id,row.AssignmentId,delivered,paper.Title,score=row.TongDiem,paper.MaxScore,correct=row.SoCauDung,total=paper.Items.Length,
            questions=paper.Items.Select(q=>{
                var detail=details[q.Id];
                return new {q.Text,q.Image,isCorrect=detail.DungSai,selected=q.Options.FirstOrDefault(o=>o.Id==detail.MaDapAnChon)?.Text,
                    answer=q.Options.Single(o=>o.Id==q.Key).Text,q.Explanation,points=detail.DiemDatDuoc};
            })});
    }
}
