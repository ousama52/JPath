using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Domain.Requirements;

/// <summary>
/// The rule engine. Given a definition, its condition rows and a user context it
/// produces exactly one requirement level.
///
/// Order of decisions:
/// 1. Outside the effective period of the definition, nothing applies.
/// 2. With no conditions, the base level of the definition applies.
/// 3. Conditions are tested by ascending priority and the first match wins.
/// 4. A condition that cannot be decided because the user has not answered
///    reports ConfirmWithAuthority rather than guessing either way.
/// 5. When every condition is decided and none matched, the item is not applicable.
/// 6. A level of Required is downgraded to ConfirmWithAuthority when no verified
///    official source backs it, so the application never claims legal certainty.
/// </summary>
public sealed class RequirementEvaluator : IRequirementEvaluator
{
    public RequirementEvaluation Evaluate(
        DocumentDefinition definition,
        IReadOnlyList<DocumentCondition> conditions,
        RequirementContext context,
        InformationSource? source = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(context);

        if (!IsWithinEffectivePeriod(definition.EffectiveFrom, definition.EffectiveTo, context.EvaluatedAt))
        {
            return new RequirementEvaluation
            {
                Level = RequirementLevel.NotApplicable,
                ReasonKey = ReasonKeys.OutsideEffectivePeriod,
                SourceId = definition.SourceId
            };
        }

        var outcome = Resolve(
            definition.BaseRequirementLevel,
            definition.SourceId,
            conditions,
            context);

        return ApplySourceDiscipline(outcome, source);
    }

    public RequirementEvaluation EvaluateTemplate(
        ChecklistTemplate template,
        IReadOnlyList<DocumentCondition> conditions,
        RequirementContext context,
        InformationSource? source = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(context);

        var outcome = Resolve(
            template.BaseRequirementLevel,
            template.SourceId,
            conditions,
            context);

        return ApplySourceDiscipline(outcome, source);
    }

    private static RequirementEvaluation Resolve(
        RequirementLevel baseLevel,
        int? sourceId,
        IReadOnlyList<DocumentCondition> conditions,
        RequirementContext context)
    {
        if (conditions.Count == 0)
        {
            return new RequirementEvaluation
            {
                Level = baseLevel,
                ReasonKey = baseLevel == RequirementLevel.ConfirmWithAuthority
                    ? ReasonKeys.NoVerifiedSource
                    : ReasonKeys.AlwaysRequiredForPathway,
                SourceId = sourceId
            };
        }

        var ordered = conditions.OrderBy(c => c.Priority).ThenBy(c => c.Id).ToList();
        var unknown = new List<string>();

        foreach (var condition in ordered)
        {
            var result = ConditionEvaluator.Evaluate(condition, context);

            switch (result)
            {
                case ConditionResult.Match:
                    return new RequirementEvaluation
                    {
                        Level = condition.ResultLevel,
                        ReasonKey = string.IsNullOrWhiteSpace(condition.ExplanationKey)
                            ? ReasonKeys.ConditionMatched
                            : condition.ExplanationKey,
                        MatchedConditionId = condition.Id,
                        SourceId = condition.SourceId ?? sourceId
                    };

                case ConditionResult.Undetermined:
                    if (!unknown.Contains(condition.Attribute, StringComparer.OrdinalIgnoreCase))
                    {
                        unknown.Add(condition.Attribute);
                    }
                    break;

                case ConditionResult.Invalid:
                    // A malformed rule must never silently become a requirement.
                    return RequirementEvaluation.ConfirmWithAuthority(
                        ReasonKeys.UnsupportedCondition,
                        unknownAttributes: null,
                        sourceId: condition.SourceId ?? sourceId);

                case ConditionResult.NoMatch:
                default:
                    break;
            }
        }

        if (unknown.Count > 0)
        {
            // The user has not told us enough. Ask, do not assume.
            return RequirementEvaluation.ConfirmWithAuthority(
                ReasonKeys.InformationMissing,
                unknown,
                sourceId);
        }

        return new RequirementEvaluation
        {
            Level = RequirementLevel.NotApplicable,
            ReasonKey = ReasonKeys.NoConditionMatched,
            SourceId = sourceId
        };
    }

    /// <summary>
    /// A hard requirement may only be presented as such when an official source
    /// backs it. With no confirmable official source the user is told to confirm
    /// with the authority instead, as required by the project rules.
    ///
    /// Whether the source has been re-checked recently is a separate concern:
    /// that is surfaced to the user through
    /// <see cref="InformationSource.LastVerifiedAt"/> and does not silently
    /// change the requirement level.
    /// </summary>
    private static RequirementEvaluation ApplySourceDiscipline(
        RequirementEvaluation evaluation,
        InformationSource? source)
    {
        if (evaluation.Level is not (RequirementLevel.Required or RequirementLevel.Conditional))
        {
            return evaluation;
        }

        var hasOfficialSource =
            source is { IsOfficial: true } && !string.IsNullOrWhiteSpace(source.Url);

        if (hasOfficialSource)
        {
            return evaluation;
        }

        return evaluation with
        {
            Level = RequirementLevel.ConfirmWithAuthority,
            ReasonKey = ReasonKeys.NoVerifiedSource
        };
    }

    internal static bool IsWithinEffectivePeriod(
        DateTimeOffset? from,
        DateTimeOffset? to,
        DateTimeOffset at)
    {
        if (from.HasValue && at < from.Value)
        {
            return false;
        }

        if (to.HasValue && at > to.Value)
        {
            return false;
        }

        return true;
    }
}
