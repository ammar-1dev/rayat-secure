using CyberLabs.Domain;

namespace CyberLabs.Api;

/// <summary>
/// Projection for a detailed student report. This does not infer historical
/// entry times or recreate answers that the platform did not save.
/// </summary>
public sealed record DetailedReportSection(Guid Id, string Title, string Type, DateTime? EnteredAt, DateTime? CompletedAt);
public sealed record DetailedReportModule(Guid Id, string Title, IReadOnlyList<DetailedReportSection> Sections);
public sealed record DetailedReportAttempt(Guid Id, Guid SectionId, int Number, DateTime StartedAt, DateTime SubmittedAt, bool Passed, decimal Percentage, decimal AwardedPoints, IReadOnlyList<ReportQuestionR14> Questions);
public sealed record DetailedReportLab(Guid RunId, string Name, string Room, DateTime StartedAt, DateTime? FinishedAt, decimal Points, decimal MaximumPoints, IReadOnlyList<DetailedReportModule> Modules, IReadOnlyList<DetailedReportAttempt> Attempts, string RoomCreator = "");

public static class DetailedStudentReport
{
    /// <summary>
    /// Titles and ordering come from the supplied current definition, not an
    /// historical snapshot. Times come only from explicitly recorded section events;
    /// old sections without events remain unknown.
    /// </summary>
    public static IReadOnlyList<DetailedReportModule> Sections(Definition definition, IEnumerable<SectionActivity> activities)
    {
        var times = activities.ToDictionary(activity => activity.SectionId);
        DetailedReportSection Convert(Section section)
        {
            times.TryGetValue(section.Id, out var value);
            return new(section.Id, section.Title, section.Type, value?.EnteredAt, value?.CompletedAt);
        }
        var modules = definition.Modules.Select(module =>
            new DetailedReportModule(module.Id, module.Name, module.Sections.Select(Convert).ToArray())).ToList();
        if (definition.FinalTest is { } final)
            modules.Add(new DetailedReportModule(final.Id, "الاختبار النهائي", [Convert(final)]));
        return modules;
    }

    /// <summary>
    /// Build one lab entry from its saved run and submitted attempts. Callers must
    /// authorize the run before invoking this method. Current definition names
    /// are labeled as such by the final report; they are not historical evidence.
    /// </summary>
    public static DetailedReportLab Lab(Run run, Lab lab, string room, Definition definition,
        IEnumerable<SectionActivity> activities, IEnumerable<Attempt> attempts,
        IReadOnlyDictionary<Guid, List<AssessmentAnswer>> facts, List<string> notes, string roomCreator = "")
    {
        var selected = attempts.Where(a => a.RunId == run.Id && a.SubmittedAt.HasValue)
            .OrderBy(a => a.CreatedAt).ThenBy(a => a.Number)
            .Select(a => new DetailedReportAttempt(a.Id, a.SectionId, a.Number, a.CreatedAt,
                a.SubmittedAt!.Value, a.Passed, a.Percentage, a.AwardedPoints,
                StudentAnswersOnly(ReportingR14.Questions(a, facts.GetValueOrDefault(a.Id, []), notes))))
            .ToArray();
        return new(run.Id, lab.Name, room, run.CreatedAt, run.FinishedAt, run.Points,
            lab.TotalPoints, Sections(definition, activities.Where(i => i.RunId == run.Id)), selected, roomCreator);
    }

    /// <summary>Return only selected responses. The correct-answer key is never copied.</summary>
    public static IReadOnlyList<ReportQuestionR14> StudentAnswersOnly(IEnumerable<ReportQuestionR14> questions) =>
        questions.Select(question => question with {
            Options = question.Options.Where(option => option.Selected)
                .Select(option => option with { Correct = false }).ToList()
        }).ToArray();
}
