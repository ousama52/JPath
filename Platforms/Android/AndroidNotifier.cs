#if ANDROID
using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;
using Application = Android.App.Application;

namespace JPN_Path.Platforms.Android;

/// <summary>
/// Schedules reminders through the Android alarm manager and posts them through a
/// broadcast receiver, so a reminder fires whether or not the app is running and
/// without any network access.
/// </summary>
public sealed class AndroidNotifier : IPlatformNotifier
{
    internal const string ChannelId = "jpnpath.reminders";
    internal const string ExtraTitle = "jpnpath.title";
    internal const string ExtraMessage = "jpnpath.message";
    internal const string ExtraId = "jpnpath.id";

    private readonly ILogger<AndroidNotifier> _logger;
    private bool _channelCreated;

    /// <summary>
    /// Immutable pending intents exist from API 23. Below that the flag is simply
    /// not set, which is the pre-23 behaviour anyway.
    /// </summary>
    private static PendingIntentFlags ImmutableFlag =>
        OperatingSystem.IsAndroidVersionAtLeast(23)
            ? PendingIntentFlags.Immutable
            : 0;

    public AndroidNotifier(ILogger<AndroidNotifier> logger)
    {
        _logger = logger;
    }

    public bool IsSupported => true;

    public async Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        // POST_NOTIFICATIONS is only requested from Android 13 onwards.
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return true;
        }

        // The permission dialog needs a UI context, and start up runs this from a
        // background task, so the request is marshalled to the main thread.
        var status = await MainThread.InvokeOnMainThreadAsync(
            () => Permissions.RequestAsync<PostNotificationsPermission>()).ConfigureAwait(false);

        return status == PermissionStatus.Granted;
    }

    public Task ScheduleAsync(
        int platformId,
        string title,
        string message,
        DateTimeOffset deliverAt,
        CancellationToken cancellationToken = default)
    {
        try
        {
            EnsureChannel();

            var context = Application.Context;

            if (context.GetSystemService(Context.AlarmService) is not AlarmManager alarmManager)
            {
                _logger.LogWarning("The alarm service is unavailable, so reminder {Id} was not scheduled.", platformId);
                return Task.CompletedTask;
            }

            var intent = new Intent(context, typeof(ReminderReceiver));
            intent.PutExtra(ExtraTitle, title);
            intent.PutExtra(ExtraMessage, message);
            intent.PutExtra(ExtraId, platformId);

            var pending = PendingIntent.GetBroadcast(
                context,
                platformId,
                intent,
                PendingIntentFlags.UpdateCurrent | ImmutableFlag);

            if (pending is null)
            {
                return Task.CompletedTask;
            }

            var triggerAt = deliverAt.ToUnixTimeMilliseconds();

            // An inexact alarm is right here: a reminder a few minutes late is fine,
            // and it is far kinder to the battery than an exact alarm. The idle
            // variant only exists from API 23, so older devices use the plain call.
            if (OperatingSystem.IsAndroidVersionAtLeast(23))
            {
                alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAt, pending);
            }
            else
            {
                alarmManager.Set(AlarmType.RtcWakeup, triggerAt, pending);
            }

            _logger.LogDebug("Reminder {Id} scheduled for {DeliverAt}.", platformId, deliverAt);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Scheduling reminder {Id} failed.", platformId);
        }

        return Task.CompletedTask;
    }

    public Task CancelAsync(int platformId, CancellationToken cancellationToken = default)
    {
        try
        {
            var context = Application.Context;

            if (context.GetSystemService(Context.AlarmService) is not AlarmManager alarmManager)
            {
                return Task.CompletedTask;
            }

            var intent = new Intent(context, typeof(ReminderReceiver));

            var pending = PendingIntent.GetBroadcast(
                context,
                platformId,
                intent,
                PendingIntentFlags.NoCreate | ImmutableFlag);

            if (pending is not null)
            {
                alarmManager.Cancel(pending);
                pending.Cancel();
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Cancelling reminder {Id} failed.", platformId);
        }

        return Task.CompletedTask;
    }

    private void EnsureChannel()
    {
        if (_channelCreated || !OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        var context = Application.Context;

        if (context.GetSystemService(Context.NotificationService) is not NotificationManager manager)
        {
            return;
        }

        var channel = new NotificationChannel(
            ChannelId,
            "Reminders",
            NotificationImportance.Default)
        {
            Description = "Deadline, document and appointment reminders."
        };

        manager.CreateNotificationChannel(channel);
        _channelCreated = true;
    }
}

/// <summary>The Android 13 notification permission, declared for the permission API.</summary>
public sealed class PostNotificationsPermission : Permissions.BasePlatformPermission
{
    public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
        [("android.permission.POST_NOTIFICATIONS", true)];
}

/// <summary>Posts the notification when the alarm fires.</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
        {
            return;
        }

        var title = intent.GetStringExtra(AndroidNotifier.ExtraTitle) ?? string.Empty;
        var message = intent.GetStringExtra(AndroidNotifier.ExtraMessage) ?? string.Empty;
        var id = intent.GetIntExtra(AndroidNotifier.ExtraId, 0);

        var builder = new NotificationCompat.Builder(context, AndroidNotifier.ChannelId);

        builder.SetContentTitle(title);
        builder.SetContentText(message);
        builder.SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo);
        builder.SetAutoCancel(true);
        builder.SetPriority((int)NotificationPriority.Default);

        var notification = builder.Build();

        if (notification is null)
        {
            return;
        }

        var manager = NotificationManagerCompat.From(context);

        if (manager is null)
        {
            return;
        }

        manager.Notify(id, notification);
    }
}
#endif
