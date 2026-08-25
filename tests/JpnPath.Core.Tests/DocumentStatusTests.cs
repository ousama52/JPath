using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

/// <summary>Tracking the documents the user actually holds, and validating them.</summary>
public class DocumentStatusTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset JapanDate(int year, int month, int day) =>
        new(year, month, day, 0, 0, 0, TimeSpan.FromHours(9));

    [Fact]
    public async Task Tracking_a_document_starts_it_at_not_started()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        Assert.NotNull(definition);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);

        Assert.Equal(DocumentStatus.NotStarted, document.Status);
        Assert.Equal(definition.Id, document.DocumentDefinitionId);
    }

    [Fact]
    public async Task Tracking_the_same_document_twice_returns_the_same_row()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        var service = database.CreateDocumentService();

        var first = await service.GetOrCreateAsync(definition!.Id);
        var second = await service.GetOrCreateAsync(definition.Id);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1, await database.UserDocuments.CountAsync());
    }

    [Fact]
    public async Task A_document_definition_that_does_not_exist_is_refused()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var service = database.CreateDocumentService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetOrCreateAsync(9999));
    }

    [Fact]
    public async Task The_status_moves_through_the_lifecycle()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.coe-application-form");
        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition!.Id);

        foreach (var status in new[]
                 {
                     DocumentStatus.Preparing,
                     DocumentStatus.Ready,
                     DocumentStatus.Submitted,
                     DocumentStatus.Processing,
                     DocumentStatus.Approved
                 })
        {
            await service.SetStatusAsync(document.Id, status);

            var current = await database.UserDocuments.GetByIdAsync(document.Id);
            Assert.NotNull(current);
            Assert.Equal(status, current.Status);
        }
    }

    [Fact]
    public async Task An_expiry_before_the_issue_date_is_rejected()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var service = database.CreateDocumentService();

        var validation = service.Validate(new UserDocument
        {
            IssueDate = JapanDate(2026, 5, 1),
            ExpiryDate = JapanDate(2026, 4, 1)
        });

        Assert.False(validation.IsValid);
        Assert.Contains(LocalizationKeys.Validation_ExpiryBeforeIssue, validation.Errors);
    }

    [Fact]
    public async Task An_issue_date_in_the_future_is_rejected()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var service = database.CreateDocumentService();

        var validation = service.Validate(new UserDocument { IssueDate = JapanDate(2026, 7, 1) });

        Assert.False(validation.IsValid);
        Assert.Contains(LocalizationKeys.Validation_IssueDateInFuture, validation.Errors);
    }

    [Fact]
    public async Task A_sensible_pair_of_dates_is_accepted()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var service = database.CreateDocumentService();

        var validation = service.Validate(new UserDocument
        {
            IssueDate = JapanDate(2026, 1, 1),
            ExpiryDate = JapanDate(2031, 1, 1)
        });

        Assert.True(validation.IsValid);
    }

    [Fact]
    public async Task Saving_an_invalid_document_leaves_the_stored_row_untouched()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition!.Id);

        document.Notes = "Original note";
        var firstSave = await service.SaveAsync(document);
        Assert.True(firstSave.IsValid);

        document.Notes = "Changed note";
        document.IssueDate = JapanDate(2026, 5, 1);
        document.ExpiryDate = JapanDate(2026, 1, 1);

        var validation = await service.SaveAsync(document);

        Assert.False(validation.IsValid);

        var stored = await database.UserDocuments.GetByIdAsync(document.Id);
        Assert.NotNull(stored);
        Assert.Equal("Original note", stored.Notes);
        Assert.Null(stored.IssueDate);
    }

    [Fact]
    public async Task A_document_cannot_be_called_ready_without_the_issue_date_it_needs()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        Assert.NotNull(definition);
        Assert.True(definition.IssueDateRequired);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);

        // Preparing is fine without the date: the user is still gathering it.
        document.Status = DocumentStatus.Preparing;
        Assert.True((await service.SaveAsync(document)).IsValid);

        document.Status = DocumentStatus.Ready;
        var validation = await service.SaveAsync(document);

        Assert.False(validation.IsValid);
        Assert.Contains(LocalizationKeys.Validation_DateRequired, validation.Errors);

        document.IssueDate = JapanDate(2020, 4, 1);
        Assert.True((await service.SaveAsync(document)).IsValid);
    }

    [Fact]
    public async Task Editing_a_users_document_never_changes_the_requirement()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.passport");
        Assert.NotNull(definition);

        var originalLevel = definition.BaseRequirementLevel;
        var originalNotes = definition.Notes;

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);

        document.IssueDate = JapanDate(2020, 4, 1);
        document.Status = DocumentStatus.Ready;
        document.Notes = "My passport is in the drawer";
        Assert.True((await service.SaveAsync(document)).IsValid);

        var reloaded = await database.Definitions.GetByKeyAsync("doc.passport");

        Assert.NotNull(reloaded);
        Assert.Equal(originalLevel, reloaded.BaseRequirementLevel);
        Assert.Equal(originalNotes, reloaded.Notes);
        Assert.DoesNotContain("drawer", reloaded.Notes, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Translation_tracking_is_recorded_separately_from_the_original()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.degree-certificate");
        Assert.NotNull(definition);
        Assert.True(definition.TranslationRequired);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);

        document.OriginalAvailable = true;
        document.CopyAvailable = true;
        document.TranslationAvailable = false;
        await service.SaveAsync(document);

        var health = service.CheckHealth(definition, document);

        Assert.False(health.OriginalOutstanding);
        Assert.False(health.CopyOutstanding);
        Assert.True(health.TranslationOutstanding);
        Assert.True(health.NeedsAttention);

        document.TranslationAvailable = true;
        await service.SaveAsync(document);

        var afterwards = service.CheckHealth(definition, document);
        Assert.False(afterwards.TranslationOutstanding);
    }

    [Fact]
    public async Task A_document_with_no_translation_requirement_is_never_flagged_for_one()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var definition = await database.Definitions.GetByKeyAsync("doc.coe-application-form");
        Assert.NotNull(definition);
        Assert.False(definition.TranslationRequired);

        var service = database.CreateDocumentService();
        var document = await service.GetOrCreateAsync(definition.Id);

        var health = service.CheckHealth(definition, document);

        Assert.False(health.TranslationOutstanding);
    }
}
