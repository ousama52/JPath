using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Data.Seed;

/// <summary>A condition described without database identifiers.</summary>
public sealed record ConditionSeed(
    string Attribute,
    ConditionOperator Operator,
    string Value,
    RequirementLevel ResultLevel,
    string ExplanationKey,
    int Priority = 0);

/// <summary>A document requirement described without database identifiers.</summary>
public sealed record DocumentSeed
{
    public required string Key { get; init; }

    public required string StageKey { get; init; }

    public required string JapaneseName { get; init; }

    public required string EnglishName { get; init; }

    public required string BurmeseName { get; init; }

    public required string DescriptionKey { get; init; }

    /// <summary>The key of the official source that backs this entry.</summary>
    public required string SourceKey { get; init; }

    public RequirementLevel BaseRequirementLevel { get; init; } = RequirementLevel.ConfirmWithAuthority;

    public string ConditionSummaryKey { get; init; } = string.Empty;

    public ProvidedBy ProvidedBy { get; init; } = ProvidedBy.Unknown;

    public bool OriginalRequired { get; init; }

    public bool CopyRequired { get; init; }

    public bool TranslationRequired { get; init; }

    public bool IssueDateRequired { get; init; }

    public int? MaximumAgeDays { get; init; }

    public bool ExpiryApplicable { get; init; }

    public DateTimeOffset? EffectiveFrom { get; init; }

    public DateTimeOffset? EffectiveTo { get; init; }

    public string Notes { get; init; } = string.Empty;

    public int SortOrder { get; init; }

    public IReadOnlyList<ConditionSeed> Conditions { get; init; } = [];
}

/// <summary>A checklist task described without database identifiers.</summary>
public sealed record ChecklistSeed
{
    public required string Key { get; init; }

    public required string StageKey { get; init; }

    public required string TitleKey { get; init; }

    public required string DescriptionKey { get; init; }

    public RequirementLevel BaseRequirementLevel { get; init; } = RequirementLevel.Recommended;

    public string? DocumentKey { get; init; }

    public string? SourceKey { get; init; }

    public int SortOrder { get; init; }
}
