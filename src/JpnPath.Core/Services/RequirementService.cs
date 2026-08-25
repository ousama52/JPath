using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

public sealed class RequirementService : IRequirementService
{
    private readonly IDocumentDefinitionRepository _definitions;
    private readonly IDocumentConditionRepository _conditions;
    private readonly IUserDocumentRepository _userDocuments;
    private readonly ISourceRepository _sources;
    private readonly IStageRepository _stages;
    private readonly IRequirementEvaluator _evaluator;
    private readonly IClock _clock;

    public RequirementService(
        IDocumentDefinitionRepository definitions,
        IDocumentConditionRepository conditions,
        IUserDocumentRepository userDocuments,
        ISourceRepository sources,
        IStageRepository stages,
        IRequirementEvaluator evaluator,
        IClock clock)
    {
        _definitions = definitions;
        _conditions = conditions;
        _userDocuments = userDocuments;
        _sources = sources;
        _stages = stages;
        _evaluator = evaluator;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ResolvedRequirement>> GetRequirementsAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.PathwayId is not { } pathwayId)
        {
            return [];
        }

        var definitions = await _definitions
            .GetByPathwayAsync(pathwayId, cancellationToken)
            .ConfigureAwait(false);

        if (definitions.Count == 0)
        {
            return [];
        }

        var context = RequirementContext.FromProfile(profile, _clock.UtcNow);
        var sources = await LoadSourcesAsync(cancellationToken).ConfigureAwait(false);
        var stages = await LoadStagesAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var userDocuments = await LoadUserDocumentsAsync(cancellationToken).ConfigureAwait(false);

        var resolved = new List<ResolvedRequirement>(definitions.Count);

        foreach (var definition in definitions)
        {
            var conditions = await _conditions
                .GetByDefinitionAsync(definition.Id, cancellationToken)
                .ConfigureAwait(false);

            var source = definition.SourceId is { } sourceId && sources.TryGetValue(sourceId, out var found)
                ? found
                : null;

            var evaluation = _evaluator.Evaluate(definition, conditions, context, source);

            // A condition can name its own source, which then explains the outcome.
            var effectiveSource = evaluation.SourceId is { } evaluatedSourceId
                                  && sources.TryGetValue(evaluatedSourceId, out var conditionSource)
                ? conditionSource
                : source;

            resolved.Add(new ResolvedRequirement
            {
                Definition = definition,
                Evaluation = evaluation,
                Source = effectiveSource,
                Stage = stages.TryGetValue(definition.StageId, out var stage) ? stage : null,
                UserDocument = userDocuments.TryGetValue(definition.Id, out var owned) ? owned : null
            });
        }

        return resolved
            .OrderBy(r => r.Stage?.SortOrder ?? int.MaxValue)
            .ThenBy(r => r.Definition.SortOrder)
            .ToList();
    }

    public async Task<ResolvedRequirement?> GetRequirementAsync(
        UserProfile profile,
        int documentDefinitionId,
        CancellationToken cancellationToken = default)
    {
        var all = await GetRequirementsAsync(profile, cancellationToken).ConfigureAwait(false);
        return all.FirstOrDefault(r => r.Definition.Id == documentDefinitionId);
    }

    public async Task<IReadOnlyList<string>> GetUnansweredAttributesAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        var all = await GetRequirementsAsync(profile, cancellationToken).ConfigureAwait(false);

        return all
            .SelectMany(r => r.Evaluation.UnknownAttributes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(a => a, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<Dictionary<int, InformationSource>> LoadSourcesAsync(CancellationToken cancellationToken)
    {
        var all = await _sources.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.ToDictionary(s => s.Id);
    }

    private async Task<Dictionary<int, Stage>> LoadStagesAsync(int pathwayId, CancellationToken cancellationToken)
    {
        var all = await _stages.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        return all.ToDictionary(s => s.Id);
    }

    private async Task<Dictionary<int, UserDocument>> LoadUserDocumentsAsync(CancellationToken cancellationToken)
    {
        var all = await _userDocuments.GetAllAsync(cancellationToken).ConfigureAwait(false);

        // Defensive: keep the most recently updated row if duplicates ever appear.
        return all
            .GroupBy(d => d.DocumentDefinitionId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.UpdatedAt).First());
    }
}
