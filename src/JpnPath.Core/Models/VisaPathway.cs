using SQLite;

namespace JpnPath.Core.Models;

/// <summary>
/// A residence-status route through the system, for example
/// 技術・人文知識・国際業務. Pathway rules are data, never code.
/// </summary>
[Table("VisaPathway")]
public class VisaPathway
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    /// <summary>Official Japanese name. Kept visible in the UI, never replaced.</summary>
    [MaxLength(200)]
    public string JapaneseName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string EnglishName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string BurmeseName { get; set; } = string.Empty;

    /// <summary>Localization key for the pathway explanation.</summary>
    [MaxLength(120)]
    public string DescriptionKey { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsAvailable { get; set; } = true;

    public int? SourceId { get; set; }
}
