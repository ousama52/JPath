using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>A practical phrase shown in Japanese, romaji, English and Burmese.</summary>
[Table("PhraseEntry")]
public class PhraseEntry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    public PhraseCategory Category { get; set; }

    [MaxLength(400)]
    public string Japanese { get; set; } = string.Empty;

    [MaxLength(400)]
    public string Romaji { get; set; } = string.Empty;

    [MaxLength(400)]
    public string English { get; set; } = string.Empty;

    [MaxLength(400)]
    public string Burmese { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
