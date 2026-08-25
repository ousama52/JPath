using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Repositories;

public interface ISourceRepository : IRepository<InformationSource>
{
    Task<InformationSource?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InformationSource>> GetOfficialAsync(CancellationToken cancellationToken = default);
}

public interface IPathwayRepository : IRepository<VisaPathway>
{
    Task<VisaPathway?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VisaPathway>> GetAvailableAsync(CancellationToken cancellationToken = default);
}

public interface IStageRepository : IRepository<Stage>
{
    Task<IReadOnlyList<Stage>> GetByPathwayAsync(int pathwayId, CancellationToken cancellationToken = default);

    Task<Stage?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Stage>> GetByPhaseAsync(
        int pathwayId,
        PreparationPhase phase,
        CancellationToken cancellationToken = default);
}

public interface IDocumentDefinitionRepository : IRepository<DocumentDefinition>
{
    Task<IReadOnlyList<DocumentDefinition>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DocumentDefinition>> GetByStageAsync(
        int stageId,
        CancellationToken cancellationToken = default);

    Task<DocumentDefinition?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
}

public interface IDocumentConditionRepository : IRepository<DocumentCondition>
{
    Task<IReadOnlyList<DocumentCondition>> GetByDefinitionAsync(
        int documentDefinitionId,
        CancellationToken cancellationToken = default);
}

public interface IChecklistTemplateRepository : IRepository<ChecklistTemplate>
{
    Task<IReadOnlyList<ChecklistTemplate>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default);

    Task<ChecklistTemplate?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
}

public interface IGuideRepository : IRepository<GuideArticle>
{
    Task<IReadOnlyList<GuideArticle>> GetByCategoryAsync(
        GuideCategory category,
        CancellationToken cancellationToken = default);

    Task<GuideArticle?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
}

public interface IPhraseRepository : IRepository<PhraseEntry>
{
    Task<IReadOnlyList<PhraseEntry>> GetByCategoryAsync(
        PhraseCategory category,
        CancellationToken cancellationToken = default);
}
