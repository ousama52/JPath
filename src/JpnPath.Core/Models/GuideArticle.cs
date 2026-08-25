using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// A reference article stored locally so the guide works without Internet.
/// Articles about official procedures carry a source.
/// </summary>
[Table("GuideArticle")]
public class GuideArticle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    public GuideCategory Category { get; set; }

    [MaxLength(300)]
    public string JapaneseTitle { get; set; } = string.Empty;

    [MaxLength(300)]
    public string EnglishTitle { get; set; } = string.Empty;

    [MaxLength(300)]
    public string BurmeseTitle { get; set; } = string.Empty;

    /// <summary>Localization key for the article body.</summary>
    [MaxLength(120)]
    public string BodyKey { get; set; } = string.Empty;

    /// <summary>Localization key describing who the article applies to.</summary>
    [MaxLength(120)]
    public string AppliesToKey { get; set; } = string.Empty;

    public PreparationPhase RelatedPhase { get; set; } = PreparationPhase.Unknown;

    public int? SourceId { get; set; }

    public int SortOrder { get; set; }

    [Ignore]
    public string SearchText => JapaneseTitle + " " + EnglishTitle + " " + BurmeseTitle + " " + Key;
}
