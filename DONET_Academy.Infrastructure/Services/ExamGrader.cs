using DONET_Academy.Core.Contracts.Tv3;
using DONET_Academy.Core.Entities;

namespace DONET_Academy.Infrastructure.Services;

public sealed record ExamGrade(double Score, int CorrectCount, List<ChiTietBaiLam> Details);

public static class ExamGrader
{
    // Paper is the immutable snapshot recorded when the attempt started.
    public static ExamGrade? Grade(Paper paper, Selection[] answers)
    {
        if (answers.Length > paper.Items.Length) return null;
        var remaining = new Dictionary<int, int>(answers.Length);
        foreach (var answer in answers)
        {
            if (answer is null || !remaining.TryAdd(answer.QuestionId, answer.OptionId)) return null;
        }

        var totalWeight = paper.Items.Sum(question => question.Weight);
        decimal correctWeight = 0;
        var correctCount = 0;
        var details = new List<ChiTietBaiLam>(paper.Items.Length);
        foreach (var question in paper.Items)
        {
            int? selected = remaining.Remove(question.Id, out var optionId) ? optionId : null;
            if (selected.HasValue && !question.Options.Any(option => option.Id == selected)) return null;
            bool correct = selected == question.Key;
            if (correct)
            {
                correctWeight += question.Weight;
                correctCount++;
            }
            details.Add(new ChiTietBaiLam
            {
                MaCauHoi = question.Id,
                MaDapAnChon = selected,
                DungSai = correct,
                DiemDatDuoc = correct ? (double)(paper.MaxScore * question.Weight / totalWeight) : 0
            });
        }
        if (remaining.Count != 0) return null;
        // Existing paper snapshots can use finer precision than the current two-decimal scale.
        var rounded = Math.Round(paper.MaxScore * correctWeight / totalWeight, 2, MidpointRounding.AwayFromZero);
        var score = correctCount == paper.Items.Length ? paper.MaxScore : Math.Min(rounded, paper.MaxScore);
        return new ExamGrade((double)score, correctCount, details);
    }
}
