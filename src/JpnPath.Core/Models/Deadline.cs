using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>A date the user must not miss. Created and evaluated entirely offline.</summary>
[Table("Deadline")]
public class Deadline
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Stored with its offset so the intended calendar date survives a device
    /// timezone change. Japan Standard Time is used for evaluation.
    /// </summary>
    public DateTimeOffset DueDate { get; set; }

    /// <summary>Days before the due date at which a reminder should fire.</summary>
    public int ReminderDays { get; set; } = 7;

    public DeadlineStatus Status { get; set; } = DeadlineStatus.Upcoming;

    public int? RelatedDocumentDefinitionId { get; set; }

    public int? RelatedChecklistItemId { get; set; }

    /// <summary>True when the app created this deadline from a rule rather than the user.</summary>
    public bool IsSystemGenerated { get; set; }

    [MaxLength(120)]
    public string SystemKey { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
