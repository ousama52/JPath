namespace JpnPath.Core.Services;

/// <summary>A reminder to be delivered at a point in time.</summary>
public sealed record NotificationRequest
{
    /// <summary>Stable key. Scheduling the same key again replaces the previous reminder.</summary>
    public required string Key { get; init; }

    public required string Title { get; init; }

    public required string Message { get; init; }

    public required DateTimeOffset DeliverAt { get; init; }
}

/// <summary>
/// Schedules local reminders. Reminders must work with no network, so the schedule
/// is persisted locally and handed to the platform notifier.
/// </summary>
public interface INotificationService
{
    Task ScheduleAsync(NotificationRequest request, CancellationToken cancellationToken = default);

    Task CancelAsync(string key, CancellationToken cancellationToken = default);

    Task CancelAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rebuilds the whole reminder schedule from the current deadlines, document
    /// expiry dates, appointments and outstanding tasks.
    /// </summary>
    Task<int> RescheduleAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The platform specific half of notifications. Implementations live under
/// Platforms so that no platform API leaks into the shared code.
/// </summary>
public interface IPlatformNotifier
{
    /// <summary>True when the platform can actually deliver a scheduled reminder.</summary>
    bool IsSupported { get; }

    Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default);

    Task ScheduleAsync(
        int platformId,
        string title,
        string message,
        DateTimeOffset deliverAt,
        CancellationToken cancellationToken = default);

    Task CancelAsync(int platformId, CancellationToken cancellationToken = default);
}
