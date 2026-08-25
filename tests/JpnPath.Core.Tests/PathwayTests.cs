using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

/// <summary>
/// The seeded reference data. These tests enforce the project rules about sources
/// and requirement levels on the bundled content itself.
/// </summary>
public class PathwayTests
{
    [Fact]
    public async Task Seeding_installs_the_engineer_pathway_and_its_stages()
    {
        await using var database = await TestDatabase.CreateAsync();
        var result = await database.SeedAsync();

        Assert.True(result.Total > 0);

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);

        Assert.NotNull(pathway);
        Assert.Equal("技術・人文知識・国際業務", pathway.JapaneseName);

        var stages = await database.Stages.GetByPathwayAsync(pathway.Id);
        Assert.Equal(8, stages.Count);
    }

    [Fact]
    public async Task Seeding_twice_does_not_duplicate_reference_data()
    {
        await using var database = await TestDatabase.CreateAsync();

        await database.SeedAsync();

        var firstDocuments = await database.Definitions.CountAsync();
        var firstConditions = await database.Conditions.CountAsync();
        var firstSources = await database.Sources.CountAsync();

        await database.SeedAsync();

        Assert.Equal(firstDocuments, await database.Definitions.CountAsync());
        Assert.Equal(firstConditions, await database.Conditions.CountAsync());
        Assert.Equal(firstSources, await database.Sources.CountAsync());
    }

    [Fact]
    public async Task Seeding_never_touches_the_data_the_user_created()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);
        var profile = new UserProfile { PathwayId = pathway!.Id, DisplayName = "Test user" };
        await database.Profiles.SaveAsync(profile);

        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var documents = database.CreateDocumentService();
        var document = await documents.GetOrCreateAsync(passport!.Id);
        document.Notes = "Keep me";
        await documents.SaveAsync(document);

        await database.CreateChecklistService().GenerateAsync(profile);
        var checklistCount = await database.ChecklistItems.CountAsync();

        // A content update, as would happen after an application upgrade.
        await database.SeedAsync();

        Assert.Equal(1, await database.Profiles.CountAsync());
        Assert.Equal(checklistCount, await database.ChecklistItems.CountAsync());

        var stored = await database.UserDocuments.GetByIdAsync(document.Id);
        Assert.NotNull(stored);
        Assert.Equal("Keep me", stored.Notes);
    }

    [Fact]
    public async Task Every_document_definition_names_an_official_source()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var definitions = await database.Definitions.GetAllAsync();
        var sources = (await database.Sources.GetAllAsync()).ToDictionary(s => s.Id);

        Assert.NotEmpty(definitions);

        foreach (var definition in definitions)
        {
            Assert.True(
                definition.SourceId.HasValue,
                $"{definition.Key} has no source.");

            Assert.True(
                sources.TryGetValue(definition.SourceId.Value, out var source),
                $"{definition.Key} points at a source that does not exist.");

            Assert.True(source!.IsOfficial, $"{definition.Key} is backed by an unofficial source.");
            Assert.False(string.IsNullOrWhiteSpace(source.Url), $"{definition.Key} has a source with no URL.");
        }
    }

    [Fact]
    public async Task Every_source_is_an_official_organization_with_a_secure_address()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var sources = await database.Sources.GetAllAsync();

        Assert.NotEmpty(sources);

        foreach (var source in sources)
        {
            Assert.True(source.IsOfficial, $"{source.Key} is not marked official.");
            Assert.StartsWith("https://", source.Url, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(source.Organization));
        }
    }

    [Fact]
    public async Task Every_document_carries_its_official_Japanese_name()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var definitions = await database.Definitions.GetAllAsync();

        foreach (var definition in definitions)
        {
            Assert.False(
                string.IsNullOrWhiteSpace(definition.JapaneseName),
                $"{definition.Key} has no Japanese name.");

            Assert.False(
                string.IsNullOrWhiteSpace(definition.EnglishName),
                $"{definition.Key} has no English name.");
        }
    }

    [Fact]
    public async Task A_conditional_document_actually_has_conditions()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var definitions = await database.Definitions.GetAllAsync();

        foreach (var definition in definitions.Where(d =>
                     d.BaseRequirementLevel == RequirementLevel.Conditional))
        {
            var conditions = await database.Conditions.GetByDefinitionAsync(definition.Id);

            Assert.True(
                conditions.Count > 0,
                $"{definition.Key} is conditional but states no condition.");
        }
    }

    [Fact]
    public async Task Every_condition_tests_a_recognised_profile_fact()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var conditions = await database.Conditions.GetAllAsync();

        Assert.NotEmpty(conditions);

        foreach (var condition in conditions)
        {
            Assert.Contains(
                condition.Attribute,
                Core.Domain.Requirements.RequirementAttributes.All);
        }
    }

    [Fact]
    public async Task Only_the_first_pathway_is_offered()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var available = await database.Pathways.GetAvailableAsync();

        Assert.Single(available);
        Assert.Equal(SeedKeys.Pathways.Gijinkoku, available[0].Key);
    }

    [Fact]
    public async Task Every_checklist_template_belongs_to_a_stage_of_the_pathway()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);
        var stageIds = (await database.Stages.GetByPathwayAsync(pathway!.Id))
            .Select(s => s.Id)
            .ToHashSet();

        var templates = await database.Templates.GetByPathwayAsync(pathway.Id);

        Assert.NotEmpty(templates);

        foreach (var template in templates)
        {
            Assert.Contains(template.StageId, stageIds);
        }
    }

    [Fact]
    public async Task The_guide_and_the_phrases_are_available_without_a_network()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var articles = await database.Guides.GetAllAsync();
        var phrases = await database.Phrases.GetAllAsync();

        Assert.NotEmpty(articles);
        Assert.NotEmpty(phrases);

        // Every phrase carries all four renderings a user might need.
        foreach (var phrase in phrases)
        {
            Assert.False(string.IsNullOrWhiteSpace(phrase.Japanese));
            Assert.False(string.IsNullOrWhiteSpace(phrase.Romaji));
            Assert.False(string.IsNullOrWhiteSpace(phrase.English));
            Assert.False(string.IsNullOrWhiteSpace(phrase.Burmese));
        }
    }
}
