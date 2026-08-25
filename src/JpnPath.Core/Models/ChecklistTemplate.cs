using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// A task defined by reference data. Generating a user checklist copies the
/// applicable templates into <see cref="ChecklistItem"/> rows.
/// </summary>
[Table("ChecklistTemplate")]
public class ChecklistTemplate
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    [Indexed]
    public int PathwayId { get; set; }

    [Indexed]
    public int StageId { get; set; }

    [MaxLength(120)]
    public string TitleKey { get; set; } = string.Empty;

    [MaxLength(120)]
    public string DescriptionKey { get; set; } = string.Empty;

    public RequirementLevel BaseRequirementLevel { get; set; } = RequirementLevel.Recommended;

    /// <summary>Set when this task exists because of a document requirement.</summary>
    public int? DocumentDefinitionId { get; set; }

    public int? SourceId { get; set; }

    public int SortOrder { get; set; }
}
