using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Domain.Requirements;

/// <summary>
/// The deterministic outcome of evaluating one document definition against one
/// user context. Carries the reason and source so the UI never has to invent one.
/// </summary>
public sealed record RequirementEvaluation
{
    public required RequirementLevel Level { get; init; }

    /// <summary>Localization key explaining the outcome in plain language.</summary>
    public string ReasonKey { get; init; } = string.Empty;

    /// <summary>The condition that decided the outcome, when one did.</summary>
    public int? MatchedConditionId { get; init; }

    /// <summary>Attributes the user has not answered that affected the outcome.</summary>
    public IReadOnlyList<string> UnknownAttributes { get; init; } = [];

    public int? SourceId { get; init; }

    /// <summary>True when the outcome depends on information the user has not provided.</summary>
    public bool NeedsMoreInformation => UnknownAttributes.Count > 0;

    public bool AppliesToUser =>
        Level is RequirementLevel.Required
              or RequirementLevel.Conditional
              or RequirementLevel.Recommended
              or RequirementLevel.Optional
              or RequirementLevel.ConfirmWithAuthority;

    /// <summary>True when the user must act on this item to complete the stage.</summary>
    public bool IsMandatory => Level is RequirementLevel.Required or RequirementLevel.Conditional;

    public static RequirementEvaluation NotApplicable(string reasonKey = ReasonKeys.NoConditionMatched) =>
        new() { Level = RequirementLevel.NotApplicable, ReasonKey = reasonKey };

    public static RequirementEvaluation ConfirmWithAuthority(
        string reasonKey,
        IReadOnlyList<string>? unknownAttributes = null,
        int? sourceId = null) =>
        new()
        {
            Level = RequirementLevel.ConfirmWithAuthority,
            ReasonKey = reasonKey,
            UnknownAttributes = unknownAttributes ?? [],
            SourceId = sourceId
        };
}

/// <summary>Localization keys used by requirement reasons.</summary>
public static class ReasonKeys
{
    public const string AlwaysRequiredForPathway = "Reason_AlwaysRequiredForPathway";
    public const string NoConditionMatched = "Reason_NoConditionMatched";
    public const string ConditionMatched = "Reason_ConditionMatched";
    public const string InformationMissing = "Reason_InformationMissing";
    public const string NoVerifiedSource = "Reason_NoVerifiedSource";
    public const string OutsideEffectivePeriod = "Reason_OutsideEffectivePeriod";
    public const string UnsupportedCondition = "Reason_UnsupportedCondition";
}
