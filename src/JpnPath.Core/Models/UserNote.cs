using SQLite;

namespace JpnPath.Core.Models;

[Table("UserNote")]
public class UserNote
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string Body { get; set; } = string.Empty;

    /// <summary>Optional link to the subject of the note, for example document:12.</summary>
    [MaxLength(120)]
    public string RelatedEntity { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
