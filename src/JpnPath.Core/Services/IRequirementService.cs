using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

/// <summary>
/// One document requirement resolved for a particular user, together with the
/// document they actually hold and the source that backs the requirement.
/// </summary>
public sealed record ResolvedRequirement
{
    public required DocumentDefinition Definition { get; init; }

    public required RequirementEvaluation Evaluation { get; init; }

    public InformationSource? Source { get; init; }

    public Stage? Stage { get; init; }

    /// <summary>Null until the user starts tracking their own copy.</summary>
    public UserDocument? UserDocument { get; init; }

    public RequirementLevel Level => Evaluation.Level;

    public bool AppliesToUser => Evaluation.Level != RequirementLevel.NotApplicable;

    public bool IsMandatory => Evaluation.IsMandatory;

    /// <summary>True when the source has not been re-checked against the live page.</summary>
    public bool SourceNeedsVerification => Source is null || !Source.IsVerified;
}

/// <summary>
/// Turns reference data plus a profile into the requirements that apply to one
/// person. This is the only place that decides applicability.
/// </summary>
public interface IRequirementService
{
    Task<IReadOnlyList<ResolvedRequirement>> GetRequirementsAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);

    Task<ResolvedRequirement?> GetRequirementAsync(
        UserProfile profile,
        int documentDefinitionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The profile questions that are currently blocking a decision, so the UI can
    /// ask for them instead of guessing.
    /// </summary>
    Task<IReadOnlyList<string>> GetUnansweredAttributesAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);
}
