using SQLite;

namespace JpnPath.Core.Models;

/// <summary>
/// A reminder persisted locally so notifications survive an app restart and work
/// without Internet.
/// </summary>
[Table("ScheduledNotification")]
public class ScheduledNotification
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>Stable key so rescheduling replaces rather than duplicates.</summary>
    [Indexed, MaxLength(160)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(600)]
    public string Message { get; set; } = string.Empty;

    public DateTimeOffset ScheduledFor { get; set; }

    public bool IsDelivered { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }

    public bool IsCancelled { get; set; }

    /// <summary>Platform notification identifier, used to cancel an OS level alarm.</summary>
    public int PlatformId { get; set; }
}
