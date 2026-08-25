using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

/// <summary>
/// Expiry and document freshness. Dates are judged in Japan Standard Time, so a
/// user in Myanmar sees the same answer as the counter in Japan would give.
/// </summary>
public class DocumentExpiryTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset JapanDate(int year, int month, int day) =>
        new(year, month, day, 0, 0, 0, TimeSpan.FromHours(9));

    [Fact]
    public async Task A_document_past_its_expiry_is_reported_as_expired()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        Assert.NotNull(definition);
        Assert.True(definition.ExpiryApplicable);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);
        document.ExpiryDate = JapanDate(2026, 5, 1);
        await service.SaveAsync(document);

        var health = service.CheckHealth(definition, document);

        Assert.True(health.IsExpired);
        Assert.True(health.DaysUntilExpiry < 0);
    }

    [Fact]
    public async Task A_document_still_in_date_is_not_reported_as_expired()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition!.Id);
        document.ExpiryDate = JapanDate(2030, 1, 1);
        await service.SaveAsync(document);

        var health = service.CheckHealth(definition, document);

        Assert.False(health.IsExpired);
        Assert.True(health.DaysUntilExpiry > 0);
    }

    [Fact]
    public async Task Refreshing_marks_expired_documents_and_leaves_the_rest_alone()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var service = database.CreateDocumentService();

        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var expired = await service.GetOrCreateAsync(passport!.Id);
        expired.IssueDate = JapanDate(2016, 5, 1);
        expired.ExpiryDate = JapanDate(2026, 5, 1);
        expired.Status = DocumentStatus.Ready;
        Assert.True((await service.SaveAsync(expired)).IsValid);

        var card = await database.Definitions.GetByKeyAsync("doc.residence-card");
        var valid = await service.GetOrCreateAsync(card!.Id);
        valid.IssueDate = JapanDate(2026, 1, 1);
        valid.ExpiryDate = JapanDate(2029, 1, 1);
        valid.Status = DocumentStatus.Ready;
        Assert.True((await service.SaveAsync(valid)).IsValid);

        var changed = await service.RefreshExpiredAsync();

        Assert.Equal(1, changed);

        var reloadedExpired = await database.UserDocuments.GetByIdAsync(expired.Id);
        var reloadedValid = await database.UserDocuments.GetByIdAsync(valid.Id);

        Assert.Equal(DocumentStatus.Expired, reloadedExpired!.Status);
        Assert.Equal(DocumentStatus.Ready, reloadedValid!.Status);
    }

    [Fact]
    public async Task Refreshing_twice_does_not_keep_rewriting_the_same_rows()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var service = database.CreateDocumentService();

        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var document = await service.GetOrCreateAsync(passport!.Id);
        document.ExpiryDate = JapanDate(2026, 5, 1);
        await service.SaveAsync(document);

        Assert.Equal(1, await service.RefreshExpiredAsync());
        Assert.Equal(0, await service.RefreshExpiredAsync());
    }

    [Fact]
    public async Task A_photograph_older_than_the_stated_limit_is_flagged()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.coe-photograph");
        Assert.NotNull(definition);
        Assert.Equal(90, definition.MaximumAgeDays);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);

        // Taken well over ninety days before the evaluation date.
        document.IssueDate = JapanDate(2026, 1, 1);
        await service.SaveAsync(document);

        var health = service.CheckHealth(definition, document);

        Assert.Equal(FreshnessResult.TooOld, health.Freshness);
        Assert.True(health.AgeInDays > 90);
    }

    [Fact]
    public async Task A_recent_photograph_is_within_the_limit()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.coe-photograph");
        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition!.Id);

        document.IssueDate = JapanDate(2026, 5, 20);
        await service.SaveAsync(document);

        var health = service.CheckHealth(definition, document);

        Assert.Equal(FreshnessResult.Fresh, health.Freshness);
    }

    [Fact]
    public async Task Freshness_cannot_be_judged_without_an_issue_date()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.coe-photograph");
        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition!.Id);

        var health = service.CheckHealth(definition, document);

        Assert.Equal(FreshnessResult.IssueDateMissing, health.Freshness);
    }

    [Fact]
    public async Task A_document_with_no_stated_limit_is_never_called_too_old()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.employment-contract");
        Assert.NotNull(definition);
        Assert.Null(definition.MaximumAgeDays);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);
        document.IssueDate = JapanDate(2020, 1, 1);
        await service.SaveAsync(document);

        var health = service.CheckHealth(definition, document);

        Assert.Equal(FreshnessResult.NotApplicable, health.Freshness);
    }

    [Fact]
    public void The_day_count_is_measured_in_Japanese_calendar_days()
    {
        // 23:00 in Myanmar on 1 June is already 01:30 on 2 June in Japan.
        var myanmarEvening = new DateTimeOffset(2026, 6, 1, 23, 0, 0, TimeSpan.FromHours(6.5));
        var dueInJapan = new DateTimeOffset(2026, 6, 2, 9, 0, 0, TimeSpan.FromHours(9));

        var days = JapanTime.DaysUntil(myanmarEvening, dueInJapan);

        Assert.Equal(0, days);
    }

    [Fact]
    public void A_date_in_the_past_counts_as_negative_days()
    {
        var now = new DateTimeOffset(2026, 6, 10, 0, 0, 0, TimeSpan.Zero);
        var due = JapanDate(2026, 6, 1);

        Assert.Equal(-9, JapanTime.DaysUntil(now, due));
    }

    [Fact]
    public void A_Japanese_date_keeps_its_calendar_day()
    {
        var instant = JapanTime.FromJapanDate(new DateOnly(2026, 4, 15));

        Assert.Equal(TimeSpan.FromHours(9), instant.Offset);
        Assert.Equal(new DateOnly(2026, 4, 15), JapanTime.DateInJapan(instant));
    }
}
