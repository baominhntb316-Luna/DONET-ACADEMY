using DONET_Academy.Core.Enums;

namespace DONET_Academy.Core.Contracts.Tv3;

public record QuestionInput(int SubjectId, string Text, string Explanation, string[] Options, int Correct,
    MucDoCauHoi? Difficulty = null, string? Image = null, int? Revision = null, string Kind = "choice");
public record ExamInput(int SubjectId, string Title, int Minutes, decimal MaxScore, ItemWeight[] Items, int? Revision = null);
public record PublishExamInput(int? Revision);
public record ItemWeight(int QuestionId, decimal Weight);
public record SubmitInput(Selection[] Answers, Selection[]? ExpectedDraft = null);
public record DraftChange(int QuestionId, int OptionId, int? ExpectedOptionId);
public record StartInput(int? AssignmentId);
public record AssignmentInput(int SubjectId,int? TeacherId,int? ExamId,int[] Students,string Title,string Instructions,DateTimeOffset Due,int? Revision=null)
{
    // Older clients omit this field on deadline edits. An explicit null means the teacher opened an essay.
    public int? PreviousExamId { get; init; } = ExamId;
}
public record HandIn(string? Essay,int? AttemptId);
public record GradeInput(decimal Score,string Comment,int Revision);
public record TemplateInput(string Name,string Condition,int Reward,int? Target=null,int? DefaultTarget=null);
public record DailyInput(int TemplateId,DateOnly Day,int? Target=null);
public record LevelInput(string Name,int Threshold);
public record Choice(int Id, string Text);
public record PaperItem(int Id, string Text, Choice[] Options, int Key, string Explanation, decimal Weight, string? Image = null);
public record Paper(string Title, int Minutes, decimal MaxScore, PaperItem[] Items);
public record Selection(int QuestionId, int OptionId);
