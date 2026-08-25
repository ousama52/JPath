using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

/// <summary>A stage with the tasks that apply to the user inside it.</summary>
public sealed record ChecklistGroup
{
    public required Stage Stage { get; init; }

    public required IReadOnlyList<ChecklistItem> Items { get; init; }

    public int CompletedCount => Items.Count(i => i.IsCompleted);

    public int MandatoryCount =>
        Items.Count(i => i.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional);

    public int MandatoryOutstandingCount =>
        Items.Count(i => !i.IsCompleted
                         && i.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional);
}

/// <summary>What a generation run changed.</summary>
public sealed record ChecklistGenerationResult
{
    public int Added { get; init; }

    public int Updated { get; init; }

    public int Removed { get; init; }

    public int Retained { get; init; }
}

/// <summary>
/// Builds and maintains the personal checklist. Generation is idempotent and
/// preserves work the user has already completed.
/// </summary>
public interface IChecklistService
{
    Task<ChecklistGenerationResult> GenerateAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChecklistGroup>> GetGroupedAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChecklistItem>> GetForStageAsync(
        int stageId,
        CancellationToken cancellationToken = default);

    Task SetCompletedAsync(
        int checklistItemId,
        bool isCompleted,
        CancellationToken cancellationToken = default);
}
