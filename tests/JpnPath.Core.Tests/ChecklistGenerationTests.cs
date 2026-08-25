using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

/// <summary>
/// Checklist generation against the real seeded database, so these cover the
/// reference data as well as the generator.
/// </summary>
public class ChecklistGenerationTests
{
    private static async Task<UserProfile> ProfileAsync(
        TestDatabase database,
        EmployerCategory category = EmployerCategory.Category3,
        TriState hasDegree = TriState.Yes,
        EmploymentType employment = EmploymentType.DirectEmployment)
    {
        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);

        Assert.NotNull(pathway);

        return new UserProfile
        {
            PathwayId = pathway.Id,
            EmployerCategory = category,
            EmploymentType = employment,
            HasUniversityDegree = hasDegree,
            CurrentPhase = PreparationPhase.Preparation
        };
    }

    [Fact]
    public async Task Generation_produces_a_checklist_for_the_engineer_pathway()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database);
        var service = database.CreateChecklistService();

        var result = await service.GenerateAsync(profile);

        Assert.True(result.Added > 0);

        var items = await database.ChecklistItems.GetByPathwayAsync(profile.PathwayId!.Value);
        Assert.NotEmpty(items);
    }

    [Fact]
    public async Task Category3_generates_the_employer_document_task()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database, EmployerCategory.Category3);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var template = await database.Templates.GetByKeyAsync("task.collect-employer-documents");
        Assert.NotNull(template);

        var item = await database.ChecklistItems.GetByTemplateAsync(template.Id);

        Assert.NotNull(item);
        Assert.Equal(RequirementLevel.Conditional, item.RequirementLevel);
    }

    [Fact]
    public async Task Category1_does_not_generate_the_category_three_employer_task()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database, EmployerCategory.Category1);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var template = await database.Templates.GetByKeyAsync("task.collect-employer-documents");
        Assert.NotNull(template);

        var item = await database.ChecklistItems.GetByTemplateAsync(template.Id);

        Assert.Null(item);
    }

    [Fact]
    public async Task An_unknown_employer_category_asks_rather_than_assuming()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database, EmployerCategory.Unknown);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var template = await database.Templates.GetByKeyAsync("task.collect-employer-documents");
        Assert.NotNull(template);

        var item = await database.ChecklistItems.GetByTemplateAsync(template.Id);

        Assert.NotNull(item);
        Assert.Equal(RequirementLevel.ConfirmWithAuthority, item.RequirementLevel);
    }

    [Fact]
    public async Task Generating_twice_does_not_duplicate_tasks()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);
        var firstCount = (await database.ChecklistItems.GetByPathwayAsync(profile.PathwayId!.Value)).Count;

        var second = await service.GenerateAsync(profile);
        var secondCount = (await database.ChecklistItems.GetByPathwayAsync(profile.PathwayId.Value)).Count;

        Assert.Equal(0, second.Added);
        Assert.Equal(firstCount, secondCount);
    }

    [Fact]
    public async Task Completed_work_survives_a_change_of_answer()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database, EmployerCategory.Category3);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var template = await database.Templates.GetByKeyAsync("task.collect-employer-documents");
        var item = await database.ChecklistItems.GetByTemplateAsync(template!.Id);
        Assert.NotNull(item);

        await service.SetCompletedAsync(item.Id, true);

        // The user learns their employer is actually Category 1.
        profile.EmployerCategory = EmployerCategory.Category1;
        await service.GenerateAsync(profile);

        var afterwards = await database.ChecklistItems.GetByIdAsync(item.Id);

        Assert.NotNull(afterwards);
        Assert.True(afterwards.IsCompleted);
        Assert.Equal(RequirementLevel.NotApplicable, afterwards.RequirementLevel);
    }

    [Fact]
    public async Task An_uncompleted_task_that_no_longer_applies_is_removed()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database, EmployerCategory.Category3);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var template = await database.Templates.GetByKeyAsync("task.collect-employer-documents");
        var item = await database.ChecklistItems.GetByTemplateAsync(template!.Id);
        Assert.NotNull(item);

        profile.EmployerCategory = EmployerCategory.Category1;
        var result = await service.GenerateAsync(profile);

        Assert.True(result.Removed > 0);
        Assert.Null(await database.ChecklistItems.GetByIdAsync(item.Id));
    }

    [Fact]
    public async Task Tasks_are_grouped_into_the_stages_of_the_journey()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var groups = await service.GetGroupedAsync(profile);

        Assert.NotEmpty(groups);
        Assert.All(groups, g => Assert.NotEmpty(g.Items));

        // The stages come back in journey order, not database order.
        var order = groups.Select(g => g.Stage.SortOrder).ToList();
        Assert.Equal(order.OrderBy(o => o), order);
    }

    [Fact]
    public async Task Completing_a_task_records_when_it_happened()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var profile = await ProfileAsync(database);
        var service = database.CreateChecklistService();

        await service.GenerateAsync(profile);

        var items = await database.ChecklistItems.GetByPathwayAsync(profile.PathwayId!.Value);
        var first = items[0];

        await service.SetCompletedAsync(first.Id, true);

        var updated = await database.ChecklistItems.GetByIdAsync(first.Id);

        Assert.NotNull(updated);
        Assert.True(updated.IsCompleted);
        Assert.NotNull(updated.CompletedAt);

        await service.SetCompletedAsync(first.Id, false);

        var reverted = await database.ChecklistItems.GetByIdAsync(first.Id);

        Assert.NotNull(reverted);
        Assert.False(reverted.IsCompleted);
        Assert.Null(reverted.CompletedAt);
    }

    [Fact]
    public async Task A_profile_without_a_pathway_generates_nothing()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var service = database.CreateChecklistService();

        var result = await service.GenerateAsync(new UserProfile { PathwayId = null });

        Assert.Equal(0, result.Added);
    }
}
