using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>A step of a pathway, aligned with a preparation phase.</summary>
[Table("Stage")]
public class Stage
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    [Indexed]
    public int PathwayId { get; set; }

    public PreparationPhase Phase { get; set; }

    [MaxLength(200)]
    public string JapaneseName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string EnglishName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string BurmeseName { get; set; } = string.Empty;

    [MaxLength(120)]
    public string TitleKey { get; set; } = string.Empty;

    [MaxLength(120)]
    public string DescriptionKey { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
