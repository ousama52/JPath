using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>The user's instance of a checklist template.</summary>
[Table("ChecklistItem")]
public class ChecklistItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TemplateId { get; set; }

    [Indexed]
    public int PathwayId { get; set; }

    [Indexed]
    public int StageId { get; set; }

    public PreparationPhase Phase { get; set; }

    [MaxLength(120)]
    public string TitleKey { get; set; } = string.Empty;

    [MaxLength(120)]
    public string DescriptionKey { get; set; } = string.Empty;

    /// <summary>Level produced by the requirement evaluator when generated.</summary>
    public RequirementLevel RequirementLevel { get; set; } = RequirementLevel.Recommended;

    [MaxLength(120)]
    public string RequirementReasonKey { get; set; } = string.Empty;

    public int? DocumentDefinitionId { get; set; }

    public int? SourceId { get; set; }

    public bool IsCompleted { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
