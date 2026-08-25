using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Repositories;

public sealed class SourceRepository(IAppDatabase database)
    : SqliteRepository<InformationSource>(database), ISourceRepository
{
    public Task<InformationSource?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(s => s.Key == key, cancellationToken);

    public Task<IReadOnlyList<InformationSource>> GetOfficialAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(s => s.IsOfficial, cancellationToken);
}

public sealed class PathwayRepository(IAppDatabase database)
    : SqliteRepository<VisaPathway>(database), IPathwayRepository
{
    public Task<VisaPathway?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(p => p.Key == key, cancellationToken);

    public async Task<IReadOnlyList<VisaPathway>> GetAvailableAsync(CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(p => p.IsAvailable, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(p => p.SortOrder).ToList();
    }
}

public sealed class StageRepository(IAppDatabase database)
    : SqliteRepository<Stage>(database), IStageRepository
{
    public async Task<IReadOnlyList<Stage>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(s => s.PathwayId == pathwayId, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(s => s.SortOrder).ToList();
    }

    public Task<Stage?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(s => s.Key == key, cancellationToken);

    public async Task<IReadOnlyList<Stage>> GetByPhaseAsync(
        int pathwayId,
        PreparationPhase phase,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            s => s.PathwayId == pathwayId && s.Phase == phase,
            cancellationToken).ConfigureAwait(false);

        return items.OrderBy(s => s.SortOrder).ToList();
    }
}

public sealed class DocumentDefinitionRepository(IAppDatabase database)
    : SqliteRepository<DocumentDefinition>(database), IDocumentDefinitionRepository
{
    public async Task<IReadOnlyList<DocumentDefinition>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(d => d.PathwayId == pathwayId, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(d => d.SortOrder).ToList();
    }

    public async Task<IReadOnlyList<DocumentDefinition>> GetByStageAsync(
        int stageId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(d => d.StageId == stageId, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(d => d.SortOrder).ToList();
    }

    public Task<DocumentDefinition?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(d => d.Key == key, cancellationToken);
}

public sealed class DocumentConditionRepository(IAppDatabase database)
    : SqliteRepository<DocumentCondition>(database), IDocumentConditionRepository
{
    public async Task<IReadOnlyList<DocumentCondition>> GetByDefinitionAsync(
        int documentDefinitionId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            c => c.DocumentDefinitionId == documentDefinitionId,
            cancellationToken).ConfigureAwait(false);

        return items.OrderBy(c => c.Priority).ThenBy(c => c.Id).ToList();
    }
}

public sealed class ChecklistTemplateRepository(IAppDatabase database)
    : SqliteRepository<ChecklistTemplate>(database), IChecklistTemplateRepository
{
    public async Task<IReadOnlyList<ChecklistTemplate>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(t => t.PathwayId == pathwayId, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(t => t.SortOrder).ToList();
    }

    public Task<ChecklistTemplate?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(t => t.Key == key, cancellationToken);
}

public sealed class GuideRepository(IAppDatabase database)
    : SqliteRepository<GuideArticle>(database), IGuideRepository
{
    public async Task<IReadOnlyList<GuideArticle>> GetByCategoryAsync(
        GuideCategory category,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(a => a.Category == category, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(a => a.SortOrder).ToList();
    }

    public Task<GuideArticle?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(a => a.Key == key, cancellationToken);
}

public sealed class PhraseRepository(IAppDatabase database)
    : SqliteRepository<PhraseEntry>(database), IPhraseRepository
{
    public async Task<IReadOnlyList<PhraseEntry>> GetByCategoryAsync(
        PhraseCategory category,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(p => p.Category == category, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(p => p.SortOrder).ToList();
    }
}
