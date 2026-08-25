using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

public class DeadlineTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset JapanDate(int year, int month, int day) =>
        new(year, month, day, 9, 0, 0, TimeSpan.FromHours(9));

    [Fact]
    public async Task A_future_deadline_is_upcoming()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var deadline = new Deadline { Title = "Visa appointment", DueDate = JapanDate(2026, 7, 1) };

        Assert.Equal(DeadlineStatus.Upcoming, service.EvaluateStatus(deadline, Now));
    }

    [Fact]
    public async Task A_deadline_due_today_in_Japan_says_so()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var deadline = new Deadline { Title = "Submit form", DueDate = JapanDate(2026, 6, 1) };

        Assert.Equal(DeadlineStatus.DueToday, service.EvaluateStatus(deadline, Now));
    }

    [Fact]
    public async Task A_past_deadline_is_overdue()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var deadline = new Deadline { Title = "Collect certificate", DueDate = JapanDate(2026, 5, 20) };

        Assert.Equal(DeadlineStatus.Overdue, service.EvaluateStatus(deadline, Now));
    }

    [Fact]
    public async Task A_completed_deadline_does_not_become_overdue()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var deadline = new Deadline
        {
            Title = "Done already",
            DueDate = JapanDate(2026, 5, 1),
            Status = DeadlineStatus.Completed
        };

        Assert.Equal(DeadlineStatus.Completed, service.EvaluateStatus(deadline, Now));
    }

    [Fact]
    public async Task A_deadline_without_a_title_is_rejected()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var validation = await service.SaveAsync(new Deadline { DueDate = JapanDate(2026, 7, 1) });

        Assert.False(validation.IsValid);
        Assert.Contains(LocalizationKeys.Validation_TitleRequired, validation.Errors);
        Assert.Equal(0, await database.Deadlines.CountAsync());
    }

    [Fact]
    public async Task A_reminder_outside_the_permitted_range_is_rejected()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var validation = await service.SaveAsync(new Deadline
        {
            Title = "Something",
            DueDate = JapanDate(2026, 7, 1),
            ReminderDays = 400
        });

        Assert.False(validation.IsValid);
        Assert.Contains(LocalizationKeys.Validation_ReminderDaysRange, validation.Errors);
    }

    [Fact]
    public async Task Saving_a_deadline_stores_it_with_its_computed_status()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        var validation = await service.SaveAsync(new Deadline
        {
            Title = "Embassy appointment",
            DueDate = JapanDate(2026, 5, 1)
        });

        Assert.True(validation.IsValid);

        var stored = (await database.Deadlines.GetAllAsync()).Single();
        Assert.Equal(DeadlineStatus.Overdue, stored.Status);
    }

    [Fact]
    public async Task Completing_a_deadline_removes_it_from_the_active_list()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        await service.SaveAsync(new Deadline { Title = "Task", DueDate = JapanDate(2026, 7, 1) });

        var active = await service.GetActiveAsync();
        Assert.Single(active);

        await service.CompleteAsync(active[0].Deadline.Id);

        Assert.Empty(await service.GetActiveAsync());
    }

    [Fact]
    public async Task The_active_list_is_ordered_by_the_nearest_date()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        await service.SaveAsync(new Deadline { Title = "Later", DueDate = JapanDate(2026, 9, 1) });
        await service.SaveAsync(new Deadline { Title = "Sooner", DueDate = JapanDate(2026, 7, 1) });

        var active = await service.GetActiveAsync();

        Assert.Equal("Sooner", active[0].Deadline.Title);
        Assert.Equal("Later", active[1].Deadline.Title);
    }

    [Fact]
    public async Task The_days_remaining_are_counted_from_today_in_Japan()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        var service = database.CreateDeadlineService();

        await service.SaveAsync(new Deadline { Title = "In ten days", DueDate = JapanDate(2026, 6, 11) });

        var active = await service.GetActiveAsync();

        Assert.Equal(10, active[0].DaysRemaining);
    }

    [Fact]
    public async Task A_document_expiry_date_becomes_a_deadline()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);
        var profile = new UserProfile { PathwayId = pathway!.Id, EmployerCategory = EmployerCategory.Category3 };

        var documents = database.CreateDocumentService();
        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var document = await documents.GetOrCreateAsync(passport!.Id);
        document.ExpiryDate = JapanDate(2027, 3, 1);
        await documents.SaveAsync(document);

        var deadlines = database.CreateDeadlineService();
        var created = await deadlines.SyncDocumentExpiryDeadlinesAsync(profile);

        Assert.True(created > 0);

        var stored = await database.Deadlines.GetAllAsync();
        Assert.Contains(stored, d => d.IsSystemGenerated && d.RelatedDocumentDefinitionId == passport.Id);
    }

    [Fact]
    public async Task Synchronising_expiry_deadlines_twice_does_not_duplicate_them()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);
        var profile = new UserProfile { PathwayId = pathway!.Id, EmployerCategory = EmployerCategory.Category3 };

        var documents = database.CreateDocumentService();
        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var document = await documents.GetOrCreateAsync(passport!.Id);
        document.ExpiryDate = JapanDate(2027, 3, 1);
        await documents.SaveAsync(document);

        var deadlines = database.CreateDeadlineService();

        await deadlines.SyncDocumentExpiryDeadlinesAsync(profile);
        var firstCount = await database.Deadlines.CountAsync();

        await deadlines.SyncDocumentExpiryDeadlinesAsync(profile);
        var secondCount = await database.Deadlines.CountAsync();

        Assert.Equal(firstCount, secondCount);
    }

    [Fact]
    public async Task A_deadline_the_user_created_is_not_rewritten_by_synchronisation()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);
        var profile = new UserProfile { PathwayId = pathway!.Id, EmployerCategory = EmployerCategory.Category3 };

        var deadlines = database.CreateDeadlineService();
        await deadlines.SaveAsync(new Deadline { Title = "My own note", DueDate = JapanDate(2026, 8, 1) });

        await deadlines.SyncDocumentExpiryDeadlinesAsync(profile);

        var mine = (await database.Deadlines.GetAllAsync()).Single(d => !d.IsSystemGenerated);

        Assert.Equal("My own note", mine.Title);
        Assert.Equal(JapanDate(2026, 8, 1), mine.DueDate);
    }
}
