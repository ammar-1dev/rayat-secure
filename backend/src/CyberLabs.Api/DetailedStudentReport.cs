using CyberLabs.Domain;

namespace CyberLabs.Api;

/// <summary>
/// Projection for a detailed student report. This does not infer historical
/// entry times or recreate answers that the platform did not save.
/// </summary>
public sealed record DetailedReportItem(string Label, string Kind, DateTime CompletedAt, decimal Points);
public sealed record DetailedReportSection(Guid Id, string Title, string Type, DateTime? EnteredAt, DateTime? CompletedAt, IReadOnlyList<DetailedReportItem> Items);
public sealed record DetailedReportModule(Guid Id, string Title, IReadOnlyList<DetailedReportSection> Sections);
public sealed record DetailedReportAttempt(Guid Id, Guid SectionId, int Number, DateTime StartedAt, DateTime SubmittedAt, bool Passed, decimal Percentage, decimal AwardedPoints, IReadOnlyList<ReportQuestionR14> Questions);
public sealed record DetailedReportLab(Guid RunId, string Name, string Room, DateTime StartedAt, DateTime? FinishedAt, decimal Points, decimal MaximumPoints, IReadOnlyList<DetailedReportModule> Modules, IReadOnlyList<DetailedReportAttempt> Attempts, string RoomCreator = "", string Kind = "", string CompletionReason = "");

public static class DetailedStudentReport
{
    /// <summary>
    /// Titles and ordering come from the supplied current definition, not an
    /// historical snapshot. Times come only from explicitly recorded section events;
    /// old sections without events remain unknown.
    /// </summary>
    public static IReadOnlyList<DetailedReportModule> Sections(Definition definition, IEnumerable<SectionActivity> activities, IEnumerable<RunItem>? items = null)
    {
        var times = activities.ToDictionary(activity => activity.SectionId);
        var recorded = (items ?? []).ToArray();
        DetailedReportSection Convert(Section section)
        {
            times.TryGetValue(section.Id, out var value);
            var events = recorded.Where(i => i.SectionId == section.Id && i.Kind is not ("Assessment" or "PracticalAssessment"))
                .OrderBy(i => i.CreatedAt).Select(i => {
                    var label = i.Kind switch {
                        "TaskFlag" => section.Flags.FirstOrDefault(f => f.Id == i.ItemId)?.Title ?? "هدف مهمة مسجل",
                        "Practice" => section.Practice.FirstOrDefault(p => p.Id == i.ItemId)?.Text ?? "تمرين مسجل",
                        "Block" or "Video" or "Simulation" => section.Blocks.FirstOrDefault(b => b.Id == i.ItemId)?.Title ?? "نشاط مسجل",
                        "Task" => "إكمال المهمة", "Clarification" => "توضيح مستخدم", "Checkpoint" => "سؤال فيديو مجتاز", _ => "نشاط مسجل"
                    };
                    if (string.IsNullOrWhiteSpace(label)) label = "نشاط مسجل";
                    return new DetailedReportItem(label, i.Kind, i.CreatedAt, i.Points);
                }).ToArray();
            return new(section.Id, section.Title, section.Type, value?.EnteredAt, value?.CompletedAt, events);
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
        IReadOnlyDictionary<Guid, List<AssessmentAnswer>> facts, List<string> notes, string roomCreator = "", IEnumerable<RunItem>? items = null)
    {
        var selected = attempts.Where(a => a.RunId == run.Id && a.SubmittedAt.HasValue)
            .OrderBy(a => a.CreatedAt).ThenBy(a => a.Number)
            .Select(a => new DetailedReportAttempt(a.Id, a.SectionId, a.Number, a.CreatedAt,
                a.SubmittedAt!.Value, a.Passed, a.Percentage, a.AwardedPoints,
                ReportingR14.Questions(a, facts.GetValueOrDefault(a.Id, []), notes)))
            .ToArray();
        return new(run.Id, lab.Name, room, run.CreatedAt, run.FinishedAt, run.Points,
            lab.TotalPoints, Sections(definition, activities.Where(i => i.RunId == run.Id), items?.Where(i => i.RunId == run.Id)), selected, roomCreator, lab.Kind, run.CompletionReason);
    }

}
