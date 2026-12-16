using CyberLabs.Api;
using CyberLabs.Domain;
using Xunit;

namespace CyberLabs.Tests;

public class DetailedStudentReportTests
{
    [Fact]
    public void Detailed_dataset_accepts_individual_zip_and_requires_identity()
    {
        var actor = new User { Role = "Doctor", Active = true, Approval = "Approved" };
        var request = new ReportRequestR14 { Dataset = "student-detail", Layout = "individual", Scope = "rooms", Columns = ["fullName"] };
        ReportingR14.Validate(request, actor);
        request.Columns = ["year"];
        var error = Assert.Throws<DomainError>(() => ReportingR14.Validate(request, actor));
        Assert.Equal("REPORT_IDENTITY_REQUIRED", error.Code);
    }

    [Fact]
    public void Keeps_module_order_and_does_not_guess_section_times_from_item_times()
    {
        var first = new Section { Title = "القسم الأول" };
        var second = new Section { Title = "القسم الثاني" };
        var final = new Section { Title = "اختبار", Type = "SectionTest" };
        var definition = new Definition { Modules = [new Module { Name = "الوحدة", Sections = [first, second] }], FinalTest = final };
        var started = DateTime.UtcNow;
        var activity = new SectionActivity { SectionId = second.Id, EnteredAt = started };
        var modules = DetailedStudentReport.Sections(definition, [activity]);
        Assert.Equal(new[] { first.Id, second.Id }, modules[0].Sections.Select(s => s.Id));
        Assert.Null(modules[0].Sections[0].EnteredAt);
        Assert.Null(modules[0].Sections[0].CompletedAt);
        Assert.Equal(started, modules[0].Sections[1].EnteredAt);
        Assert.Null(modules[0].Sections[1].CompletedAt);
        Assert.Equal(final.Id, modules[1].Sections.Single().Id);
    }

    [Fact]
    public void Lab_preserves_recorded_scores_and_only_includes_submitted_own_attempts()
    {
        var run = new Run { Points = 8, FinishedAt = DateTime.UtcNow };
        var section = new Section { Type = "SectionTest" };
        var definition = new Definition { FinalTest = section };
        var correct = new Option { Text = "المفتاح", Correct = true };
        var wrong = new Option { Text = "إجابة الطالب", Correct = false };
        var question = new Question { Text = "سؤال", Options = [correct, wrong] };
        var attempt = new Attempt { RunId = run.Id, SectionId = section.Id, Number = 1, SubmittedAt = DateTime.UtcNow, Questions = Json.Write(new[] { question }), Answers = Json.Write(new Dictionary<Guid, List<Guid>> { [question.Id] = [wrong.Id] }), Percentage = 0, AwardedPoints = 0 };
        var ongoing = new Attempt { RunId = run.Id, SectionId = section.Id, Number = 2 };
        var otherRun = new Attempt { RunId = Guid.NewGuid(), SectionId = section.Id, SubmittedAt = DateTime.UtcNow };
        var report = DetailedStudentReport.Lab(run, new Lab { Name = "مختبر", TotalPoints = 10 }, "غرفة", definition, [], [attempt, ongoing, otherRun], new Dictionary<Guid, List<AssessmentAnswer>>(), [], "د. منشئ الغرفة");
        Assert.Equal("د. منشئ الغرفة", report.RoomCreator);
        Assert.Equal(8, report.Points);
        Assert.Single(report.Attempts);
        Assert.Single(report.Attempts[0].Questions[0].Options);
        Assert.DoesNotContain("المفتاح", Json.Write(report));
    }

    [Fact]
    public void Student_answer_projection_excludes_unselected_correct_answer_key()
    {
        var question = new ReportQuestionR14(Guid.NewGuid(), "سؤال", "SingleChoice", 1, 0, false, true, "نتيجة محفوظة",
            [new ReportOptionR14("اختيار الطالب", true, false, null), new ReportOptionR14("المفتاح الصحيح السري", false, true, null)], null);
        var projected = DetailedStudentReport.StudentAnswersOnly([question]).Single();
        Assert.Single(projected.Options);
        Assert.Equal("اختيار الطالب", projected.Options[0].Text);
        Assert.False(projected.Options[0].Correct);
        Assert.False(projected.Correct);
        Assert.DoesNotContain("المفتاح الصحيح السري", Json.Write(projected));
    }
}
