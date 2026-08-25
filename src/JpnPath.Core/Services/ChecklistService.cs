using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

/// <summary>
/// Generates the personal checklist from the pathway templates.
///
/// A template becomes a task when the requirement behind it applies to the user.
/// Templates tied to a document inherit that document conditions, so the task list
/// changes when the user answers a question differently, without any rule living
/// in the UI.
///
/// Generation never deletes a task the user has completed. If an answer changes so
/// that a completed task no longer applies, the task stays with its new level so
/// the user can see it and decide, rather than having their work disappear.
/// </summary>
public sealed class ChecklistService : IChecklistService
{
    private readonly IChecklistTemplateRepository _templates;
    private readonly IChecklistRepository _items;
    private readonly IDocumentConditionRepository _conditions;
    private readonly IStageRepository _stages;
    private readonly ISourceRepository _sources;
    private readonly IRequirementEvaluator _evaluator;
    private readonly IClock _clock;
    private readonly ILogger<ChecklistService> _logger;

    public ChecklistService(
        IChecklistTemplateRepository templates,
        IChecklistRepository items,
        IDocumentConditionRepository conditions,
        IStageRepository stages,
        ISourceRepository sources,
        IRequirementEvaluator evaluator,
        IClock clock,
        ILogger<ChecklistService> logger)
    {
        _templates = templates;
        _items = items;
        _conditions = conditions;
        _stages = stages;
        _sources = sources;
        _evaluator = evaluator;
        _clock = clock;
        _logger = logger;
    }

    public async Task<ChecklistGenerationResult> GenerateAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.PathwayId is not { } pathwayId)
        {
            return new ChecklistGenerationResult();
        }

        var templates = await _templates.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var existing = await _items.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var existingByTemplate = existing.ToDictionary(i => i.TemplateId);

        var stages = await _stages.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var stagesById = stages.ToDictionary(s => s.Id);

        var allSources = await _sources.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var sourcesById = allSources.ToDictionary(s => s.Id);

        var context = RequirementContext.FromProfile(profile, _clock.UtcNow);

        var added = 0;
        var updated = 0;
        var removed = 0;
        var retained = 0;
        var seenTemplateIds = new HashSet<int>();

        foreach (var template in templates)
        {
            seenTemplateIds.Add(template.Id);

            var conditions = template.DocumentDefinitionId is { } definitionId
                ? await _conditions.GetByDefinitionAsync(definitionId, cancellationToken).ConfigureAwait(false)
                : (IReadOnlyList<DocumentCondition>)[];

            var source = template.SourceId is { } sourceId && sourcesById.TryGetValue(sourceId, out var found)
                ? found
                : null;

            var evaluation = _evaluator.EvaluateTemplate(template, conditions, context, source);
            var applies = evaluation.Level != RequirementLevel.NotApplicable;

            existingByTemplate.TryGetValue(template.Id, out var item);

            if (!applies)
            {
                if (item is null)
                {
                    continue;
                }

                if (item.IsCompleted)
                {
                    // Keep completed work. Show it as no longer applicable.
                    item.RequirementLevel = RequirementLevel.NotApplicable;
                    item.RequirementReasonKey = evaluation.ReasonKey;
                    item.UpdatedAt = _clock.UtcNow;

                    await _items.UpdateAsync(item, cancellationToken).ConfigureAwait(false);
                    retained++;
                }
                else
                {
                    await _items.DeleteAsync(item, cancellationToken).ConfigureAwait(false);
                    removed++;
                }

                continue;
            }

            var phase = stagesById.TryGetValue(template.StageId, out var stage)
                ? stage.Phase
                : PreparationPhase.Unknown;

            if (item is null)
            {
                await _items.InsertAsync(
                    new ChecklistItem
                    {
                        TemplateId = template.Id,
                        PathwayId = pathwayId,
                        StageId = template.StageId,
                        Phase = phase,
                        TitleKey = template.TitleKey,
                        DescriptionKey = template.DescriptionKey,
                        RequirementLevel = evaluation.Level,
                        RequirementReasonKey = evaluation.ReasonKey,
                        DocumentDefinitionId = template.DocumentDefinitionId,
                        SourceId = evaluation.SourceId ?? template.SourceId,
                        SortOrder = template.SortOrder,
                        CreatedAt = _clock.UtcNow,
                        UpdatedAt = _clock.UtcNow
                    },
                    cancellationToken).ConfigureAwait(false);

                added++;
                continue;
            }

            var changed =
                item.RequirementLevel != evaluation.Level ||
                !string.Equals(item.RequirementReasonKey, evaluation.ReasonKey, StringComparison.Ordinal) ||
                item.StageId != template.StageId ||
                item.Phase != phase ||
                !string.Equals(item.TitleKey, template.TitleKey, StringComparison.Ordinal) ||
                !string.Equals(item.DescriptionKey, template.DescriptionKey, StringComparison.Ordinal) ||
                item.SortOrder != template.SortOrder;

            if (!changed)
            {
                continue;
            }

            item.StageId = template.StageId;
            item.Phase = phase;
            item.TitleKey = template.TitleKey;
            item.DescriptionKey = template.DescriptionKey;
            item.RequirementLevel = evaluation.Level;
            item.RequirementReasonKey = evaluation.ReasonKey;
            item.DocumentDefinitionId = template.DocumentDefinitionId;
            item.SourceId = evaluation.SourceId ?? template.SourceId;
            item.SortOrder = template.SortOrder;
            item.UpdatedAt = _clock.UtcNow;

            await _items.UpdateAsync(item, cancellationToken).ConfigureAwait(false);
            updated++;
        }

        // Tasks whose template no longer exists in the reference data.
        foreach (var orphan in existing.Where(i => !seenTemplateIds.Contains(i.TemplateId)))
        {
            if (orphan.IsCompleted)
            {
                retained++;
                continue;
            }

            await _items.DeleteAsync(orphan, cancellationToken).ConfigureAwait(false);
            removed++;
        }

        _logger.LogInformation(
            "Checklist generated. Added: {Added}, updated: {Updated}, removed: {Removed}, retained: {Retained}.",
            added,
            updated,
            removed,
            retained);

        return new ChecklistGenerationResult
        {
            Added = added,
            Updated = updated,
            Removed = removed,
            Retained = retained
        };
    }

    public async Task<IReadOnlyList<ChecklistGroup>> GetGroupedAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.PathwayId is not { } pathwayId)
        {
            return [];
        }

        var stages = await _stages.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var items = await _items.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var byStage = items.GroupBy(i => i.StageId).ToDictionary(g => g.Key, g => g.ToList());

        var groups = new List<ChecklistGroup>(stages.Count);

        foreach (var stage in stages)
        {
            var stageItems = byStage.TryGetValue(stage.Id, out var found)
                ? found.OrderBy(i => i.SortOrder).ToList()
                : [];

            if (stageItems.Count == 0)
            {
                continue;
            }

            groups.Add(new ChecklistGroup { Stage = stage, Items = stageItems });
        }

        return groups;
    }

    public Task<IReadOnlyList<ChecklistItem>> GetForStageAsync(
        int stageId,
        CancellationToken cancellationToken = default) =>
        _items.GetByStageAsync(stageId, cancellationToken);

    public async Task SetCompletedAsync(
        int checklistItemId,
        bool isCompleted,
        CancellationToken cancellationToken = default)
    {
        var item = await _items.GetByIdAsync(checklistItemId, cancellationToken).ConfigureAwait(false);

        if (item is null)
        {
            throw new InvalidOperationException($"Checklist item {checklistItemId} no longer exists.");
        }

        if (item.IsCompleted == isCompleted)
        {
            return;
        }

        item.IsCompleted = isCompleted;
        item.CompletedAt = isCompleted ? _clock.UtcNow : null;
        item.UpdatedAt = _clock.UtcNow;

        await _items.UpdateAsync(item, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Checklist item updated. ChecklistItemId: {ItemId}, completed: {Completed}.",
            item.Id,
            isCompleted);
    }
}
