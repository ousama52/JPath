using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

/// <summary>
/// The dashboard. It has to be deterministic rule based logic, so these tests pin
/// the arithmetic and the ordering rather than sampling it.
/// </summary>
public class ProgressCalculationTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static async Task<UserProfile> SetUpAsync(
        TestDatabase database,
        EmployerCategory category = EmployerCategory.Category3)
    {
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);

        var profile = new UserProfile
        {
            PathwayId = pathway!.Id,
            EmployerCategory = category,
            EmploymentType = EmploymentType.DirectEmployment,
            HasUniversityDegree = TriState.Yes,
            HasProfessionalQualification = TriState.No,
            IsLanguageRelatedOccupation = TriState.No,
            HasJapaneseLanguageCertificate = TriState.No,
            CurrentPhase = PreparationPhase.Preparation,
            OnboardingCompleted = true
        };

        await database.CreateChecklistService().GenerateAsync(profile);

        return profile;
    }

    [Fact]
    public async Task Progress_starts_at_zero_and_reaches_one_hundred()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        var dashboard = database.CreateDashboardService();
        var start = await dashboard.BuildAsync(profile);

        Assert.Equal(0, start.Progress.MandatoryPercent);
        Assert.True(start.Progress.MandatoryTotal > 0);

        var checklist = database.CreateChecklistService();
        var items = await database.ChecklistItems.GetByPathwayAsync(profile.PathwayId!.Value);

        foreach (var item in items.Where(i =>
                     i.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional))
        {
            await checklist.SetCompletedAsync(item.Id, true);
        }

        var finish = await dashboard.BuildAsync(profile);

        Assert.Equal(100, finish.Progress.MandatoryPercent);
    }

    [Fact]
    public async Task Progress_counts_only_the_tasks_that_apply_and_are_mandatory()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        var items = await database.ChecklistItems.GetByPathwayAsync(profile.PathwayId!.Value);

        var expectedMandatory = items.Count(i =>
            i.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional);

        var expectedApplicable = items.Count(i => i.RequirementLevel != RequirementLevel.NotApplicable);

        Assert.Equal(expectedMandatory, snapshot.Progress.MandatoryTotal);
        Assert.Equal(expectedApplicable, snapshot.Progress.AllTotal);
        Assert.True(snapshot.Progress.MandatoryTotal <= snapshot.Progress.AllTotal);
    }

    [Fact]
    public async Task An_empty_checklist_reports_zero_rather_than_dividing_by_zero()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(new UserProfile { PathwayId = null });

        Assert.Equal(0, snapshot.Progress.MandatoryPercent);
        Assert.Equal(0d, snapshot.Progress.MandatoryFraction);
    }

    [Fact]
    public async Task The_next_steps_favour_the_stage_the_user_is_in()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        profile.CurrentPhase = PreparationPhase.CertificateOfEligibility;

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        Assert.NotEmpty(snapshot.NextSteps);
        Assert.Equal(PreparationPhase.CertificateOfEligibility, snapshot.NextSteps[0].Phase);
    }

    [Fact]
    public async Task The_next_steps_put_required_work_before_suggestions()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        var weights = snapshot.NextSteps
            .Where(s => s.Phase == profile.CurrentPhase)
            .Select(s => s.Level switch
            {
                RequirementLevel.Required => 0,
                RequirementLevel.Conditional => 1,
                RequirementLevel.ConfirmWithAuthority => 2,
                RequirementLevel.Recommended => 3,
                _ => 4
            })
            .ToList();

        Assert.Equal(weights.OrderBy(w => w), weights);
    }

    [Fact]
    public async Task A_missing_required_document_becomes_a_warning()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        Assert.NotEmpty(snapshot.Warnings);
    }

    [Fact]
    public async Task An_expired_document_outranks_a_missing_one()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        var documents = database.CreateDocumentService();
        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var document = await documents.GetOrCreateAsync(passport!.Id);
        document.ExpiryDate = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.FromHours(9));
        await documents.SaveAsync(document);

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        // Warnings come back most urgent first.
        var severities = snapshot.Warnings.Select(w => w.Severity).ToList();
        Assert.Equal(severities.OrderByDescending(s => s), severities);
    }

    [Fact]
    public async Task Unanswered_questions_are_counted_and_surfaced()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database, EmployerCategory.Unknown);

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        Assert.True(snapshot.UnansweredQuestionCount > 0);
    }

    [Fact]
    public async Task Answering_every_question_leaves_nothing_undecided()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database, EmployerCategory.Category3);

        var dashboard = database.CreateDashboardService();
        var snapshot = await dashboard.BuildAsync(profile);

        Assert.Equal(0, snapshot.UnansweredQuestionCount);
    }

    [Fact]
    public async Task The_dashboard_is_deterministic()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var profile = await SetUpAsync(database);

        var dashboard = database.CreateDashboardService();

        var first = await dashboard.BuildAsync(profile);
        var second = await dashboard.BuildAsync(profile);

        Assert.Equal(first.Progress.MandatoryPercent, second.Progress.MandatoryPercent);
        Assert.Equal(first.Warnings.Count, second.Warnings.Count);
        Assert.Equal(
            first.NextSteps.Select(s => s.TitleKey),
            second.NextSteps.Select(s => s.TitleKey));
    }
}
