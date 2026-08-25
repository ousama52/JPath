using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Writes the bundled reference data. Matching is by stable key, so running this
/// again updates official content in place. It never reads or writes user tables,
/// which is what keeps a content update from destroying somebody preparation work.
/// </summary>
public sealed class DataSeeder : IDataSeeder
{
    private readonly ISourceRepository _sources;
    private readonly IPathwayRepository _pathways;
    private readonly IStageRepository _stages;
    private readonly IDocumentDefinitionRepository _documents;
    private readonly IDocumentConditionRepository _conditions;
    private readonly IChecklistTemplateRepository _templates;
    private readonly IGuideRepository _guides;
    private readonly IPhraseRepository _phrases;
    private readonly ILogger<DataSeeder> _logger;

    public DataSeeder(
        ISourceRepository sources,
        IPathwayRepository pathways,
        IStageRepository stages,
        IDocumentDefinitionRepository documents,
        IDocumentConditionRepository conditions,
        IChecklistTemplateRepository templates,
        IGuideRepository guides,
        IPhraseRepository phrases,
        ILogger<DataSeeder> logger)
    {
        _sources = sources;
        _pathways = pathways;
        _stages = stages;
        _documents = documents;
        _conditions = conditions;
        _templates = templates;
        _guides = guides;
        _phrases = phrases;
        _logger = logger;
    }

    public async Task<SeedResult> SeedAsync(CancellationToken cancellationToken = default)
    {
        var sourceIds = await SeedSourcesAsync(cancellationToken).ConfigureAwait(false);
        var (pathwayId, pathwaysWritten) = await SeedPathwayAsync(sourceIds, cancellationToken).ConfigureAwait(false);
        var (stageIds, stagesWritten) = await SeedStagesAsync(pathwayId, cancellationToken).ConfigureAwait(false);

        var (documentIds, documentsWritten, conditionsWritten) =
            await SeedDocumentsAsync(pathwayId, stageIds, sourceIds, cancellationToken).ConfigureAwait(false);

        var templatesWritten =
            await SeedTemplatesAsync(pathwayId, stageIds, documentIds, sourceIds, cancellationToken).ConfigureAwait(false);

        var guidesWritten = await SeedGuidesAsync(sourceIds, cancellationToken).ConfigureAwait(false);
        var phrasesWritten = await SeedPhrasesAsync(cancellationToken).ConfigureAwait(false);

        var result = new SeedResult
        {
            SourcesWritten = sourceIds.Count,
            PathwaysWritten = pathwaysWritten,
            StagesWritten = stagesWritten,
            DocumentsWritten = documentsWritten,
            ConditionsWritten = conditionsWritten,
            TemplatesWritten = templatesWritten,
            GuidesWritten = guidesWritten,
            PhrasesWritten = phrasesWritten
        };

        _logger.LogInformation(
            "Reference data ready. Sources: {Sources}, documents: {Documents}, conditions: {Conditions}, tasks: {Tasks}, guides: {Guides}, phrases: {Phrases}.",
            result.SourcesWritten,
            result.DocumentsWritten,
            result.ConditionsWritten,
            result.TemplatesWritten,
            result.GuidesWritten,
            result.PhrasesWritten);

        return result;
    }

    private async Task<Dictionary<string, int>> SeedSourcesAsync(CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var seed in SeedSources.All())
        {
            var existing = await _sources.GetByKeyAsync(seed.Key, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                await _sources.InsertAsync(seed, cancellationToken).ConfigureAwait(false);
                map[seed.Key] = seed.Id;
                continue;
            }

            existing.Organization = seed.Organization;
            existing.Title = seed.Title;
            existing.Url = seed.Url;
            existing.Language = seed.Language;
            existing.IsOfficial = seed.IsOfficial;
            existing.Notes = seed.Notes;
            existing.EffectiveFrom = seed.EffectiveFrom;
            existing.EffectiveTo = seed.EffectiveTo;

            // LastVerifiedAt is preserved: a human verification is not undone by a re-seed.
            await _sources.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
            map[seed.Key] = existing.Id;
        }

        return map;
    }

    private async Task<(int PathwayId, int Written)> SeedPathwayAsync(
        IReadOnlyDictionary<string, int> sourceIds,
        CancellationToken cancellationToken)
    {
        var written = 0;
        var pathwayId = 0;

        foreach (var seed in SeedPathways.All())
        {
            seed.SourceId = Lookup(sourceIds, SeedKeys.Sources.IsaResidenceStatusList);

            var existing = await _pathways.GetByKeyAsync(seed.Key, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                await _pathways.InsertAsync(seed, cancellationToken).ConfigureAwait(false);
                pathwayId = seed.Id;
            }
            else
            {
                existing.JapaneseName = seed.JapaneseName;
                existing.EnglishName = seed.EnglishName;
                existing.BurmeseName = seed.BurmeseName;
                existing.DescriptionKey = seed.DescriptionKey;
                existing.SortOrder = seed.SortOrder;
                existing.IsAvailable = seed.IsAvailable;
                existing.SourceId = seed.SourceId;

                await _pathways.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
                pathwayId = existing.Id;
            }

            written++;
        }

        return (pathwayId, written);
    }

    private async Task<(Dictionary<string, int> StageIds, int Written)> SeedStagesAsync(
        int pathwayId,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        var written = 0;

        foreach (var seed in SeedPathways.Stages())
        {
            var stage = seed.ToStage(pathwayId);
            var existing = await _stages.GetByKeyAsync(seed.Key, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                await _stages.InsertAsync(stage, cancellationToken).ConfigureAwait(false);
                map[seed.Key] = stage.Id;
            }
            else
            {
                existing.PathwayId = pathwayId;
                existing.Phase = stage.Phase;
                existing.JapaneseName = stage.JapaneseName;
                existing.EnglishName = stage.EnglishName;
                existing.BurmeseName = stage.BurmeseName;
                existing.TitleKey = stage.TitleKey;
                existing.DescriptionKey = stage.DescriptionKey;
                existing.SortOrder = stage.SortOrder;

                await _stages.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
                map[seed.Key] = existing.Id;
            }

            written++;
        }

        return (map, written);
    }

    private async Task<(Dictionary<string, int> DocumentIds, int Documents, int Conditions)> SeedDocumentsAsync(
        int pathwayId,
        IReadOnlyDictionary<string, int> stageIds,
        IReadOnlyDictionary<string, int> sourceIds,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        var documentsWritten = 0;
        var conditionsWritten = 0;

        foreach (var seed in SeedDocuments.All())
        {
            var definition = new DocumentDefinition
            {
                Key = seed.Key,
                JapaneseName = seed.JapaneseName,
                EnglishName = seed.EnglishName,
                BurmeseName = seed.BurmeseName,
                DescriptionKey = seed.DescriptionKey,
                PathwayId = pathwayId,
                StageId = Lookup(stageIds, seed.StageKey) ?? 0,
                BaseRequirementLevel = seed.BaseRequirementLevel,
                ConditionSummaryKey = seed.ConditionSummaryKey,
                ProvidedBy = seed.ProvidedBy,
                OriginalRequired = seed.OriginalRequired,
                CopyRequired = seed.CopyRequired,
                TranslationRequired = seed.TranslationRequired,
                IssueDateRequired = seed.IssueDateRequired,
                MaximumAgeDays = seed.MaximumAgeDays,
                ExpiryApplicable = seed.ExpiryApplicable,
                SourceId = Lookup(sourceIds, seed.SourceKey),
                EffectiveFrom = seed.EffectiveFrom,
                EffectiveTo = seed.EffectiveTo,
                Notes = seed.Notes,
                SortOrder = seed.SortOrder
            };

            var existing = await _documents.GetByKeyAsync(seed.Key, cancellationToken).ConfigureAwait(false);
            int definitionId;

            if (existing is null)
            {
                await _documents.InsertAsync(definition, cancellationToken).ConfigureAwait(false);
                definitionId = definition.Id;
            }
            else
            {
                definition.Id = existing.Id;
                await _documents.UpdateAsync(definition, cancellationToken).ConfigureAwait(false);
                definitionId = existing.Id;
            }

            map[seed.Key] = definitionId;
            documentsWritten++;

            conditionsWritten += await ReplaceConditionsAsync(
                definitionId,
                seed,
                sourceIds,
                cancellationToken).ConfigureAwait(false);
        }

        return (map, documentsWritten, conditionsWritten);
    }

    /// <summary>
    /// Conditions are reference data with no user state, so they are replaced
    /// wholesale for the definition being seeded. This keeps a removed rule from
    /// lingering in the database.
    /// </summary>
    private async Task<int> ReplaceConditionsAsync(
        int definitionId,
        DocumentSeed seed,
        IReadOnlyDictionary<string, int> sourceIds,
        CancellationToken cancellationToken)
    {
        var existing = await _conditions
            .GetByDefinitionAsync(definitionId, cancellationToken)
            .ConfigureAwait(false);

        foreach (var stale in existing)
        {
            await _conditions.DeleteAsync(stale, cancellationToken).ConfigureAwait(false);
        }

        var written = 0;

        foreach (var condition in seed.Conditions)
        {
            await _conditions.InsertAsync(
                new DocumentCondition
                {
                    DocumentDefinitionId = definitionId,
                    Attribute = condition.Attribute,
                    Operator = condition.Operator,
                    Value = condition.Value,
                    ResultLevel = condition.ResultLevel,
                    ExplanationKey = condition.ExplanationKey,
                    Priority = condition.Priority,
                    SourceId = Lookup(sourceIds, seed.SourceKey)
                },
                cancellationToken).ConfigureAwait(false);

            written++;
        }

        return written;
    }

    private async Task<int> SeedTemplatesAsync(
        int pathwayId,
        IReadOnlyDictionary<string, int> stageIds,
        IReadOnlyDictionary<string, int> documentIds,
        IReadOnlyDictionary<string, int> sourceIds,
        CancellationToken cancellationToken)
    {
        var written = 0;

        foreach (var seed in SeedChecklists.All())
        {
            var template = new ChecklistTemplate
            {
                Key = seed.Key,
                PathwayId = pathwayId,
                StageId = Lookup(stageIds, seed.StageKey) ?? 0,
                TitleKey = seed.TitleKey,
                DescriptionKey = seed.DescriptionKey,
                BaseRequirementLevel = seed.BaseRequirementLevel,
                DocumentDefinitionId = seed.DocumentKey is null ? null : Lookup(documentIds, seed.DocumentKey),
                SourceId = seed.SourceKey is null ? null : Lookup(sourceIds, seed.SourceKey),
                SortOrder = seed.SortOrder
            };

            var existing = await _templates.GetByKeyAsync(seed.Key, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                await _templates.InsertAsync(template, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                template.Id = existing.Id;
                await _templates.UpdateAsync(template, cancellationToken).ConfigureAwait(false);
            }

            written++;
        }

        return written;
    }

    private async Task<int> SeedGuidesAsync(
        IReadOnlyDictionary<string, int> sourceIds,
        CancellationToken cancellationToken)
    {
        var written = 0;

        foreach (var seed in SeedGuides.All())
        {
            var article = seed.ToArticle(Lookup(sourceIds, seed.SourceKey));
            var existing = await _guides.GetByKeyAsync(seed.Key, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                await _guides.InsertAsync(article, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                article.Id = existing.Id;
                await _guides.UpdateAsync(article, cancellationToken).ConfigureAwait(false);
            }

            written++;
        }

        return written;
    }

    private async Task<int> SeedPhrasesAsync(CancellationToken cancellationToken)
    {
        var existing = await _phrases.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var byKey = existing.ToDictionary(p => p.Key, StringComparer.Ordinal);
        var written = 0;

        foreach (var seed in SeedPhrases.All())
        {
            if (byKey.TryGetValue(seed.Key, out var current))
            {
                seed.Id = current.Id;
                await _phrases.UpdateAsync(seed, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _phrases.InsertAsync(seed, cancellationToken).ConfigureAwait(false);
            }

            written++;
        }

        return written;
    }

    private static int? Lookup(IReadOnlyDictionary<string, int> map, string key) =>
        map.TryGetValue(key, out var id) ? id : null;
}
