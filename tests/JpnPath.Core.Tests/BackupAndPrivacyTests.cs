using System.Text.Json;
using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JpnPath.Core.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace JpnPath.Core.Tests;

/// <summary>
/// Export, restore and deletion. Privacy is a feature here, so these tests check
/// what the app stores as well as what it can give back.
/// </summary>
public class BackupAndPrivacyTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static BackupService CreateBackup(TestDatabase database) =>
        new(
            database.Profiles,
            database.Pathways,
            database.UserDocuments,
            database.Definitions,
            database.ChecklistItems,
            database.Templates,
            database.Deadlines,
            database.Appointments,
            database.Contacts,
            database.Notes,
            database.Expenses,
            database.ScheduledNotifications,
            database.Clock,
            NullLogger<BackupService>.Instance);

    private static async Task<UserProfile> PopulateAsync(TestDatabase database)
    {
        await database.SeedAsync();

        var pathway = await database.Pathways.GetByKeyAsync(SeedKeys.Pathways.Gijinkoku);

        var profile = new UserProfile
        {
            PathwayId = pathway!.Id,
            DisplayName = "Test user",
            EmployerCategory = EmployerCategory.Category3,
            HasUniversityDegree = TriState.Yes,
            OnboardingCompleted = true
        };

        await database.Profiles.SaveAsync(profile);
        await database.CreateChecklistService().GenerateAsync(profile);

        var documents = database.CreateDocumentService();
        var passport = await database.Definitions.GetByKeyAsync("doc.passport");
        var document = await documents.GetOrCreateAsync(passport!.Id);
        document.IssueDate = new DateTimeOffset(2020, 4, 1, 0, 0, 0, TimeSpan.FromHours(9));
        document.Status = DocumentStatus.Ready;
        document.Notes = "In the top drawer";
        Assert.True((await documents.SaveAsync(document)).IsValid);

        await database.Contacts.InsertAsync(new Contact
        {
            Name = "Employer contact",
            PhoneNumber = "000-0000-0000",
            IsEmergencyContact = true
        });

        return profile;
    }

    [Fact]
    public async Task An_export_contains_the_data_the_user_created()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await PopulateAsync(database);

        var json = await CreateBackup(database).ExportToJsonAsync();

        Assert.False(string.IsNullOrWhiteSpace(json));

        var payload = JsonSerializer.Deserialize<BackupPayload>(json);

        Assert.NotNull(payload);
        Assert.NotNull(payload.Profile);
        Assert.Equal(SeedKeys.Pathways.Gijinkoku, payload.PathwayKey);
        Assert.NotEmpty(payload.Documents);
        Assert.NotEmpty(payload.Contacts);
    }

    [Fact]
    public async Task An_export_does_not_carry_the_official_reference_content()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await PopulateAsync(database);

        var json = await CreateBackup(database).ExportToJsonAsync();

        // Reference data is bundled with the app; a backup is the user's own data.
        Assert.DoesNotContain("在留資格認定証明書交付申請書", json, StringComparison.Ordinal);
        Assert.DoesNotContain("moj.go.jp", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_backup_survives_the_identifiers_changing()
    {
        await using var source = await TestDatabase.CreateAsync(new TestClock(Now));
        await PopulateAsync(source);

        var json = await CreateBackup(source).ExportToJsonAsync();

        await using var target = await TestDatabase.CreateAsync(new TestClock(Now));
        await target.SeedAsync();

        var result = await CreateBackup(target).ImportFromJsonAsync(json);

        Assert.True(result.Succeeded);

        var profile = await target.Profiles.GetCurrentAsync();
        Assert.NotNull(profile);
        Assert.Equal("Test user", profile.DisplayName);

        var passport = await target.Definitions.GetByKeyAsync("doc.passport");
        var document = await target.UserDocuments.GetByDefinitionAsync(passport!.Id);

        Assert.NotNull(document);
        Assert.Equal(DocumentStatus.Ready, document.Status);
        Assert.Equal("In the top drawer", document.Notes);
    }

    [Fact]
    public async Task A_file_that_is_not_a_backup_is_refused_without_losing_anything()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await PopulateAsync(database);

        var before = await database.UserDocuments.CountAsync();

        var result = await CreateBackup(database).ImportFromJsonAsync("this is not json");

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.ErrorKey);
        Assert.Equal(before, await database.UserDocuments.CountAsync());
    }

    [Fact]
    public async Task An_empty_import_is_refused()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await database.SeedAsync();

        var result = await CreateBackup(database).ImportFromJsonAsync(string.Empty);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Deleting_removes_the_user_data_and_keeps_the_app_working()
    {
        await using var database = await TestDatabase.CreateAsync(new TestClock(Now));
        await PopulateAsync(database);

        var deleted = await CreateBackup(database).DeleteAllUserDataAsync();

        Assert.True(deleted > 0);

        Assert.Equal(0, await database.Profiles.CountAsync());
        Assert.Equal(0, await database.UserDocuments.CountAsync());
        Assert.Equal(0, await database.ChecklistItems.CountAsync());
        Assert.Equal(0, await database.Contacts.CountAsync());

        // The official content survives, so the app is still usable afterwards.
        Assert.True(await database.Definitions.CountAsync() > 0);
        Assert.True(await database.Sources.CountAsync() > 0);
        Assert.True(await database.Guides.CountAsync() > 0);
    }

    [Fact]
    public void The_profile_stores_no_sensitive_identifiers()
    {
        var forbidden = new[]
        {
            "Passport", "PassportNumber", "ResidenceCardNumber", "BankAccount",
            "Password", "MyNumber", "CreditCard"
        };

        var properties = typeof(UserProfile).GetProperties().Select(p => p.Name).ToList();

        foreach (var name in forbidden)
        {
            Assert.DoesNotContain(name, properties, StringComparer.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void The_user_document_stores_no_sensitive_identifiers()
    {
        var properties = typeof(UserDocument).GetProperties().Select(p => p.Name).ToList();

        foreach (var name in new[] { "Number", "PassportNumber", "ResidenceCardNumber", "Password" })
        {
            Assert.DoesNotContain(name, properties, StringComparer.OrdinalIgnoreCase);
        }

        // An attachment is a local path only. Nothing here uploads it.
        Assert.Contains("LocalFilePath", properties);
    }

    [Fact]
    public void An_expense_record_holds_no_banking_details()
    {
        var properties = typeof(ExpenseEntry).GetProperties().Select(p => p.Name).ToList();

        foreach (var name in new[] { "AccountNumber", "CardNumber", "Bank", "Iban" })
        {
            Assert.DoesNotContain(name, properties, StringComparer.OrdinalIgnoreCase);
        }
    }
}
