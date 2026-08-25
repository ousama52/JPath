using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.Services;

/// <summary>
/// Chooses the platform notifier. Android schedules a real alarm; the desktop and
/// Apple targets record the schedule without an operating system alarm, which is
/// enough for the offline behaviour the app promises on the primary target.
/// </summary>
public static class PlatformNotifierFactory
{
    public static IPlatformNotifier Create(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);

#if ANDROID
        return new JPN_Path.Platforms.Android.AndroidNotifier(
            loggerFactory.CreateLogger<JPN_Path.Platforms.Android.AndroidNotifier>());
#else
        return new UnsupportedPlatformNotifier(
            loggerFactory.CreateLogger<UnsupportedPlatformNotifier>());
#endif
    }
}

/// <summary>
/// Used where operating system scheduling is not wired up. The reminder is still
/// stored locally, so the app can show it in the deadline list: it simply does not
/// raise a system notification. It never pretends to have scheduled one.
/// </summary>
public sealed class UnsupportedPlatformNotifier : IPlatformNotifier
{
    private readonly ILogger<UnsupportedPlatformNotifier> _logger;

    public UnsupportedPlatformNotifier(ILogger<UnsupportedPlatformNotifier> logger)
    {
        _logger = logger;
    }

    public bool IsSupported => false;

    public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task ScheduleAsync(
        int platformId,
        string title,
        string message,
        DateTimeOffset deliverAt,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Reminder {PlatformId} recorded for {DeliverAt} without a system notification on this platform.",
            platformId,
            deliverAt);

        return Task.CompletedTask;
    }

    public Task CancelAsync(int platformId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
