using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

/// <summary>
/// Keeps the reminder schedule in the local database and mirrors it to the
/// platform notifier. Persisting the schedule means reminders survive a restart
/// and can be rebuilt after the user changes an answer, all without a network.
/// </summary>
public sealed class NotificationService : INotificationService
{
    /// <summary>Setting key for whether the user wants reminders at all.</summary>
    public const string EnabledSettingKey = "notifications.enabled";

    private const string DeadlineKeyPrefix = "deadline.";
    private const string AppointmentKeyPrefix = "appointment.";
    private const string ChecklistKeyPrefix = "checklist.";

    private readonly IScheduledNotificationRepository _scheduled;
    private readonly IDeadlineRepository _deadlines;
    private readonly IAppointmentRepository _appointments;
    private readonly IChecklistRepository _checklist;
    private readonly IUserProfileRepository _profiles;
    private readonly ISettingsRepository _settings;
    private readonly IPlatformNotifier _notifier;
    private readonly ILocalizationService _localization;
    private readonly IClock _clock;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IScheduledNotificationRepository scheduled,
        IDeadlineRepository deadlines,
        IAppointmentRepository appointments,
        IChecklistRepository checklist,
        IUserProfileRepository profiles,
        ISettingsRepository settings,
        IPlatformNotifier notifier,
        ILocalizationService localization,
        IClock clock,
        ILogger<NotificationService> logger)
    {
        _scheduled = scheduled;
        _deadlines = deadlines;
        _appointments = appointments;
        _checklist = checklist;
        _profiles = profiles;
        _settings = settings;
        _notifier = notifier;
        _localization = localization;
        _clock = clock;
        _logger = logger;
    }

    public async Task ScheduleAsync(NotificationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Key))
        {
            throw new ArgumentException("A notification key is required.", nameof(request));
        }

        var existing = await _scheduled.GetByKeyAsync(request.Key, cancellationToken).ConfigureAwait(false);

        var record = existing ?? new ScheduledNotification
        {
            Key = request.Key,
            PlatformId = StablePlatformId(request.Key)
        };

        record.Title = request.Title;
        record.Message = request.Message;
        record.ScheduledFor = request.DeliverAt;
        record.IsCancelled = false;
        record.IsDelivered = false;
        record.DeliveredAt = null;

        if (record.Id == 0)
        {
            await _scheduled.InsertAsync(record, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _scheduled.UpdateAsync(record, cancellationToken).ConfigureAwait(false);
        }

        // A reminder in the past is recorded but not handed to the platform.
        if (request.DeliverAt <= _clock.UtcNow)
        {
            return;
        }

        if (!_notifier.IsSupported)
        {
            return;
        }

        await _notifier
            .ScheduleAsync(record.PlatformId, record.Title, record.Message, record.ScheduledFor, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task CancelAsync(string key, CancellationToken cancellationToken = default)
    {
        var existing = await _scheduled.GetByKeyAsync(key, cancellationToken).ConfigureAwait(false);

        if (existing is null)
        {
            return;
        }

        existing.IsCancelled = true;
        await _scheduled.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);

        if (_notifier.IsSupported)
        {
            await _notifier.CancelAsync(existing.PlatformId, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task CancelAllAsync(CancellationToken cancellationToken = default)
    {
        var all = await _scheduled.GetAllAsync(cancellationToken).ConfigureAwait(false);

        foreach (var record in all.Where(r => !r.IsCancelled))
        {
            record.IsCancelled = true;
            await _scheduled.UpdateAsync(record, cancellationToken).ConfigureAwait(false);

            if (_notifier.IsSupported)
            {
                await _notifier.CancelAsync(record.PlatformId, cancellationToken).ConfigureAwait(false);
            }
        }

        _logger.LogInformation("Cancelled {Count} scheduled reminders.", all.Count);
    }

    public async Task<int> RescheduleAllAsync(CancellationToken cancellationToken = default)
    {
        var enabled = await IsEnabledAsync(cancellationToken).ConfigureAwait(false);

        if (!enabled)
        {
            await CancelAllAsync(cancellationToken).ConfigureAwait(false);
            return 0;
        }

        await CancelAllAsync(cancellationToken).ConfigureAwait(false);

        var scheduledCount = 0;

        scheduledCount += await ScheduleDeadlinesAsync(cancellationToken).ConfigureAwait(false);
        scheduledCount += await ScheduleAppointmentsAsync(cancellationToken).ConfigureAwait(false);
        scheduledCount += await ScheduleChecklistNudgeAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Scheduled {Count} reminders.", scheduledCount);

        return scheduledCount;
    }

    private async Task<bool> IsEnabledAsync(CancellationToken cancellationToken)
    {
        var stored = await _settings.GetAsync(EnabledSettingKey, cancellationToken).ConfigureAwait(false);

        // Reminders are on by default: they are the point of the deadline feature.
        return !bool.TryParse(stored, out var enabled) || enabled;
    }

    private async Task<int> ScheduleDeadlinesAsync(CancellationToken cancellationToken)
    {
        var active = await _deadlines.GetActiveAsync(cancellationToken).ConfigureAwait(false);
        var count = 0;

        foreach (var deadline in active)
        {
            var remindAt = deadline.DueDate.AddDays(-deadline.ReminderDays);

            if (remindAt <= _clock.UtcNow)
            {
                continue;
            }

            var daysBefore = deadline.ReminderDays;

            var message = daysBefore == 0
                ? _localization.Format(LocalizationKeys.Notification_DeadlineDueToday, deadline.Title)
                : _localization.Format(LocalizationKeys.Notification_DeadlineBody, deadline.Title, daysBefore);

            await ScheduleAsync(
                new NotificationRequest
                {
                    Key = DeadlineKeyPrefix + deadline.Id,
                    Title = _localization.Get(LocalizationKeys.Notification_DeadlineTitle),
                    Message = message,
                    DeliverAt = remindAt
                },
                cancellationToken).ConfigureAwait(false);

            count++;
        }

        return count;
    }

    private async Task<int> ScheduleAppointmentsAsync(CancellationToken cancellationToken)
    {
        var upcoming = await _appointments
            .GetUpcomingAsync(_clock.UtcNow, cancellationToken)
            .ConfigureAwait(false);

        var count = 0;

        foreach (var appointment in upcoming.Where(a => a.ReminderEnabled))
        {
            var remindAt = appointment.ScheduledAt.AddHours(-appointment.ReminderHoursBefore);

            if (remindAt <= _clock.UtcNow)
            {
                continue;
            }

            var localTime = JapanTime.ToJapan(appointment.ScheduledAt);

            await ScheduleAsync(
                new NotificationRequest
                {
                    Key = AppointmentKeyPrefix + appointment.Id,
                    Title = _localization.Get(LocalizationKeys.Notification_AppointmentTitle),
                    Message = _localization.Format(
                        LocalizationKeys.Notification_AppointmentBody,
                        appointment.Title,
                        localTime.ToString("yyyy-MM-dd HH:mm", _localization.CurrentCulture)),
                    DeliverAt = remindAt
                },
                cancellationToken).ConfigureAwait(false);

            count++;
        }

        return count;
    }

    /// <summary>
    /// A single weekly nudge when tasks are outstanding for the current stage.
    /// One reminder, not one per task.
    /// </summary>
    private async Task<int> ScheduleChecklistNudgeAsync(CancellationToken cancellationToken)
    {
        var profile = await _profiles.GetCurrentAsync(cancellationToken).ConfigureAwait(false);

        if (profile?.PathwayId is not { } pathwayId)
        {
            return 0;
        }

        var items = await _checklist.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);

        var outstanding = items.Count(i =>
            !i.IsCompleted &&
            i.Phase == profile.CurrentPhase &&
            i.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional);

        if (outstanding == 0)
        {
            return 0;
        }

        await ScheduleAsync(
            new NotificationRequest
            {
                Key = ChecklistKeyPrefix + profile.CurrentPhase,
                Title = _localization.Get(LocalizationKeys.Notification_ChecklistTitle),
                Message = _localization.Format(LocalizationKeys.Notification_ChecklistBody, outstanding),
                DeliverAt = _clock.UtcNow.AddDays(7)
            },
            cancellationToken).ConfigureAwait(false);

        return 1;
    }

    /// <summary>
    /// A deterministic non-negative identifier for a key, so the platform alarm for
    /// a given reminder can be replaced or cancelled across app restarts.
    /// </summary>
    internal static int StablePlatformId(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        unchecked
        {
            const int offsetBasis = unchecked((int)2166136261);
            var hash = offsetBasis;

            foreach (var character in key)
            {
                hash = (hash ^ character) * 16777619;
            }

            return hash & 0x7FFFFFFF;
        }
    }
}
