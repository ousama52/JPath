using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JpnPath.Core.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace JpnPath.Core.Tests;

/// <summary>
/// Reminders and the offline promise. The scheduler keeps its own record so a
/// reminder survives a restart and needs no network at any point.
/// </summary>
public class OfflineAndNotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Records what the platform was asked to do, without touching an OS.</summary>
    private sealed class RecordingNotifier : IPlatformNotifier
    {
        public List<(int Id, DateTimeOffset At)> Scheduled { get; } = [];

        public List<int> Cancelled { get; } = [];

        public bool IsSupported => true;

        public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task ScheduleAsync(
            int platformId,
            string title,
            string message,
            DateTimeOffset deliverAt,
            CancellationToken cancellationToken = default)
        {
            Scheduled.Add((platformId, deliverAt));
            return Task.CompletedTask;
        }

        public Task CancelAsync(int platformId, CancellationToken cancellationToken = default)
        {
            Cancelled.Add(platformId);
            return Task.CompletedTask;
        }
    }

    private static NotificationService CreateService(
        TestDatabase database,
        IPlatformNotifier notifier) =>
        new(
            database.ScheduledNotifications,
            database.Deadlines,
            database.Appointments,
            database.ChecklistItems,
            database.Profiles,
            database.Settings,
            notifier,
            database.Localization,
            database.Clock,
            NullLogger<NotificationService>.Instance);

    private static DateTimeOffset JapanDate(int year, int month, int day) =>
        new(year, month, day, 9, 0, 0, TimeSpan.FromHours(9));

    [Fact]
    public async Task A_reminder_is_persisted_so_it_survives_a_restart()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        await service.ScheduleAsync(new NotificationRequest
        {
            Key = "test.reminder",
            Title = "Title",
            Message = "Message",
            DeliverAt = Now.AddDays(3)
        });

        var stored = await database.ScheduledNotifications.GetByKeyAsync("test.reminder");

        Assert.NotNull(stored);
        Assert.False(stored.IsDelivered);
        Assert.False(stored.IsCancelled);
        Assert.Single(notifier.Scheduled);
    }

    [Fact]
    public async Task Scheduling_the_same_key_replaces_rather_than_duplicates()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = CreateService(database, new RecordingNotifier());

        await service.ScheduleAsync(new NotificationRequest
        {
            Key = "test.reminder",
            Title = "First",
            Message = "First",
            DeliverAt = Now.AddDays(3)
        });

        await service.ScheduleAsync(new NotificationRequest
        {
            Key = "test.reminder",
            Title = "Second",
            Message = "Second",
            DeliverAt = Now.AddDays(5)
        });

        Assert.Equal(1, await database.ScheduledNotifications.CountAsync());

        var stored = await database.ScheduledNotifications.GetByKeyAsync("test.reminder");
        Assert.Equal("Second", stored!.Title);
    }

    [Fact]
    public async Task A_reminder_in_the_past_is_recorded_but_not_handed_to_the_platform()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        await service.ScheduleAsync(new NotificationRequest
        {
            Key = "test.past",
            Title = "Title",
            Message = "Message",
            DeliverAt = Now.AddDays(-1)
        });

        Assert.NotNull(await database.ScheduledNotifications.GetByKeyAsync("test.past"));
        Assert.Empty(notifier.Scheduled);
    }

    [Fact]
    public async Task Cancelling_tells_the_platform_and_marks_the_record()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        await service.ScheduleAsync(new NotificationRequest
        {
            Key = "test.reminder",
            Title = "Title",
            Message = "Message",
            DeliverAt = Now.AddDays(3)
        });

        await service.CancelAsync("test.reminder");

        var stored = await database.ScheduledNotifications.GetByKeyAsync("test.reminder");

        Assert.True(stored!.IsCancelled);
        Assert.Single(notifier.Cancelled);
    }

    [Fact]
    public async Task Turning_reminders_off_clears_the_schedule()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        var deadlines = database.CreateDeadlineService();
        await deadlines.SaveAsync(new Deadline
        {
            Title = "Something",
            DueDate = JapanDate(2026, 8, 1),
            ReminderDays = 7
        });

        Assert.True(await service.RescheduleAllAsync() > 0);

        await database.Settings.SetAsync(NotificationService.EnabledSettingKey, "false");

        Assert.Equal(0, await service.RescheduleAllAsync());

        var records = await database.ScheduledNotifications.GetAllAsync();
        Assert.All(records, r => Assert.True(r.IsCancelled));
    }

    [Fact]
    public async Task A_deadline_reminder_fires_the_stated_number_of_days_beforehand()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        var deadlines = database.CreateDeadlineService();
        await deadlines.SaveAsync(new Deadline
        {
            Title = "Appointment",
            DueDate = JapanDate(2026, 8, 1),
            ReminderDays = 10
        });

        await service.RescheduleAllAsync();

        var scheduled = notifier.Scheduled.Single();

        Assert.Equal(JapanDate(2026, 8, 1).AddDays(-10), scheduled.At);
    }

    [Fact]
    public async Task An_appointment_reminder_uses_the_hours_the_user_chose()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        var when = JapanDate(2026, 7, 15);

        await database.Appointments.InsertAsync(new Appointment
        {
            Title = "Embassy",
            ScheduledAt = when,
            ReminderEnabled = true,
            ReminderHoursBefore = 24
        });

        await service.RescheduleAllAsync();

        Assert.Contains(notifier.Scheduled, s => s.At == when.AddHours(-24));
    }

    [Fact]
    public async Task An_appointment_with_reminders_switched_off_schedules_nothing()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        await database.Appointments.InsertAsync(new Appointment
        {
            Title = "Embassy",
            ScheduledAt = JapanDate(2026, 7, 15),
            ReminderEnabled = false
        });

        await service.RescheduleAllAsync();

        Assert.Empty(notifier.Scheduled);
    }

    [Fact]
    public async Task Outstanding_tasks_produce_one_nudge_rather_than_one_per_task()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);

        var profile = new UserProfile
        {
            PathwayId = pathway!.Id,
            EmployerCategory = EmployerCategory.Category3,
            HasUniversityDegree = TriState.Yes,
            CurrentPhase = PreparationPhase.Preparation,
            OnboardingCompleted = true
        };

        await database.Profiles.SaveAsync(profile);
        await database.CreateChecklistService().GenerateAsync(profile);

        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        await service.RescheduleAllAsync();

        var nudges = await database.ScheduledNotifications.GetAllAsync();

        Assert.Single(nudges, n => n.Key.StartsWith("checklist.", StringComparison.Ordinal));
    }

    [Fact]
    public void A_reminder_identifier_is_stable_across_restarts()
    {
        var first = NotificationService.StablePlatformId("deadline.42");
        var second = NotificationService.StablePlatformId("deadline.42");
        var other = NotificationService.StablePlatformId("deadline.43");

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
        Assert.True(first >= 0);
    }

    [Fact]
    public async Task Every_core_screen_works_from_the_local_database_alone()
    {
        // There is no network client anywhere in the core, so this exercises the
        // full read path and proves it needs nothing but the local file.
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);

        var profile = new UserProfile
        {
            PathwayId = pathway!.Id,
            EmployerCategory = EmployerCategory.Category3,
            HasUniversityDegree = TriState.Yes,
            IsLanguageRelatedOccupation = TriState.No,
            HasProfessionalQualification = TriState.No,
            HasJapaneseLanguageCertificate = TriState.No,
            EmploymentType = EmploymentType.DirectEmployment,
            OnboardingCompleted = true
        };

        await database.Profiles.SaveAsync(profile);
        await database.CreateChecklistService().GenerateAsync(profile);

        Assert.NotEmpty(await database.CreateChecklistService().GetGroupedAsync(profile));
        Assert.NotEmpty(await database.CreateRequirementService().GetRequirementsAsync(profile));
        Assert.NotEmpty(await database.Guides.GetAllAsync());
        Assert.NotEmpty(await database.Phrases.GetAllAsync());
        Assert.NotEmpty(await database.Sources.GetAllAsync());

        var dashboard = await database.CreateDashboardService().BuildAsync(profile);
        Assert.NotNull(dashboard.Progress);
    }
}
