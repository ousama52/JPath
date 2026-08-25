using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// The document the user actually holds. Kept separate from
/// <see cref="DocumentDefinition"/> so requirements and possessions never merge.
/// </summary>
[Table("UserDocument")]
public class UserDocument
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int DocumentDefinitionId { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.NotStarted;

    public DateTimeOffset? IssueDate { get; set; }

    public DateTimeOffset? ExpiryDate { get; set; }

    public bool OriginalAvailable { get; set; }

    public bool CopyAvailable { get; set; }

    public bool TranslationAvailable { get; set; }

    public bool TranslationChecked { get; set; }

    /// <summary>
    /// Path to a locally stored attachment. Attachments are never uploaded or
    /// synchronized, and the path is never written to logs.
    /// </summary>
    [MaxLength(400)]
    public string? LocalFilePath { get; set; }

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
