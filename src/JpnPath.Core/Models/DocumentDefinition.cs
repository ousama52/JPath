using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// What a procedure requires. This is reference data derived from an official
/// source. It is never mixed with what the user actually possesses.
/// </summary>
[Table("DocumentDefinition")]
public class DocumentDefinition
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(200)]
    public string JapaneseName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string EnglishName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string BurmeseName { get; set; } = string.Empty;

    /// <summary>Localization key for the plain-language explanation.</summary>
    [MaxLength(120)]
    public string DescriptionKey { get; set; } = string.Empty;

    [Indexed]
    public int PathwayId { get; set; }

    [Indexed]
    public int StageId { get; set; }

    /// <summary>
    /// The level that applies when no condition rows exist for this definition.
    /// Definitions without a verified source must use ConfirmWithAuthority.
    /// </summary>
    public RequirementLevel BaseRequirementLevel { get; set; } = RequirementLevel.ConfirmWithAuthority;

    /// <summary>Human-readable summary of the condition, for display only.</summary>
    [MaxLength(120)]
    public string ConditionSummaryKey { get; set; } = string.Empty;

    public ProvidedBy ProvidedBy { get; set; } = ProvidedBy.Unknown;

    public bool OriginalRequired { get; set; }

    public bool CopyRequired { get; set; }

    public bool TranslationRequired { get; set; }

    public bool IssueDateRequired { get; set; }

    /// <summary>Maximum permitted age of the document in days. Null means no stated limit.</summary>
    public int? MaximumAgeDays { get; set; }

    public bool ExpiryApplicable { get; set; }

    public int? SourceId { get; set; }

    public DateTimeOffset? EffectiveFrom { get; set; }

    public DateTimeOffset? EffectiveTo { get; set; }

    [MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
