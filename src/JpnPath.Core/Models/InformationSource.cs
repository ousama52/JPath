using SQLite;

namespace JpnPath.Core.Models;

/// <summary>
/// An official publication that backs an immigration requirement.
/// Blogs, forums and commercial sites are never stored as authoritative sources.
/// </summary>
[Table("InformationSource")]
public class InformationSource
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>Stable key used by seed data so records are not duplicated on re-seed.</summary>
    [Indexed, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Organization { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Language { get; set; } = "ja";

    public DateTimeOffset? PublishedDate { get; set; }

    /// <summary>
    /// Null means the content has not been verified against the official source
    /// by a human. The UI must surface this instead of implying certainty.
    /// </summary>
    public DateTimeOffset? LastVerifiedAt { get; set; }

    public DateTimeOffset? EffectiveFrom { get; set; }

    public DateTimeOffset? EffectiveTo { get; set; }

    [MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;

    /// <summary>True when the organization is an official Japanese public body.</summary>
    public bool IsOfficial { get; set; } = true;

    [Ignore]
    public bool IsVerified => LastVerifiedAt.HasValue;
}
