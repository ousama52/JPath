using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// A declarative rule that decides whether a document definition applies to a
/// particular user, and at which requirement level. Stored as data so the rule
/// and its source stay together and stay testable.
/// </summary>
[Table("DocumentCondition")]
public class DocumentCondition
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int DocumentDefinitionId { get; set; }

    /// <summary>
    /// Name of the profile fact being tested, for example EmployerCategory.
    /// Resolved by <see cref="Domain.Requirements.RequirementContext"/>.
    /// </summary>
    [MaxLength(80)]
    public string Attribute { get; set; } = string.Empty;

    public ConditionOperator Operator { get; set; }

    /// <summary>Comparison value. For In/NotIn a comma separated list.</summary>
    [MaxLength(200)]
    public string Value { get; set; } = string.Empty;

    /// <summary>Level applied when this condition matches.</summary>
    public RequirementLevel ResultLevel { get; set; } = RequirementLevel.Conditional;

    /// <summary>Localization key explaining, in plain language, why this applies.</summary>
    [MaxLength(120)]
    public string ExplanationKey { get; set; } = string.Empty;

    public int? SourceId { get; set; }

    /// <summary>Lower numbers are evaluated first. The first match wins.</summary>
    public int Priority { get; set; }
}
