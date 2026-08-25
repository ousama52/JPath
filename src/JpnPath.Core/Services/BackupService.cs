using System.Text.Json;
using System.Text.Json.Serialization;
using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

/// <summary>
/// The shape of an export file. Keys are used for the pathway and document
/// references so a backup can be restored after a content update changed the
/// numeric identifiers.
/// </summary>
public sealed class BackupPayload
{
    public const int CurrentFormatVersion = 1;

    [JsonPropertyName("formatVersion")]
    public int FormatVersion { get; set; } = CurrentFormatVersion;

    [JsonPropertyName("exportedAt")]
    public DateTimeOffset ExportedAt { get; set; }

    [JsonPropertyName("profile")]
    public UserProfile? Profile { get; set; }

    [JsonPropertyName("pathwayKey")]
    public string? PathwayKey { get; set; }

    [JsonPropertyName("documents")]
    public List<BackupDocument> Documents { get; set; } = [];

    [JsonPropertyName("checklist")]
    public List<BackupChecklistItem> Checklist { get; set; } = [];

    [JsonPropertyName("deadlines")]
    public List<Deadline> Deadlines { get; set; } = [];

    [JsonPropertyName("appointments")]
    public List<Appointment> Appointments { get; set; } = [];

    [JsonPropertyName("contacts")]
    public List<Contact> Contacts { get; set; } = [];

    [JsonPropertyName("notes")]
    public List<UserNote> Notes { get; set; } = [];

    [JsonPropertyName("expenses")]
    public List<ExpenseEntry> Expenses { get; set; } = [];
}

/// <summary>A tracked document, keyed by the document definition rather than its id.</summary>
public sealed class BackupDocument
{
    [JsonPropertyName("definitionKey")]
    public string DefinitionKey { get; set; } = string.Empty;

    [JsonPropertyName("document")]
    public UserDocument? Document { get; set; }
}

/// <summary>A checklist item, keyed by its template.</summary>
public sealed class BackupChecklistItem
{
    [JsonPropertyName("templateKey")]
    public string TemplateKey { get; set; } = string.Empty;

    [JsonPropertyName("isCompleted")]
    public bool IsCompleted { get; set; }

    [JsonPropertyName("completedAt")]
    public DateTimeOffset? CompletedAt { get; set; }
}

public sealed class BackupService : IBackupService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IUserProfileRepository _profiles;
    private readonly IPathwayRepository _pathways;
    private readonly IUserDocumentRepository _userDocuments;
    private readonly IDocumentDefinitionRepository _definitions;
    private readonly IChecklistRepository _checklistItems;
    private readonly IChecklistTemplateRepository _templates;
    private readonly IDeadlineRepository _deadlines;
    private readonly IAppointmentRepository _appointments;
    private readonly IContactRepository _contacts;
    private readonly INoteRepository _notes;
    private readonly IExpenseRepository _expenses;
    private readonly IScheduledNotificationRepository _scheduled;
    private readonly IClock _clock;
    private readonly ILogger<BackupService> _logger;

    public BackupService(
        IUserProfileRepository profiles,
        IPathwayRepository pathways,
        IUserDocumentRepository userDocuments,
        IDocumentDefinitionRepository definitions,
        IChecklistRepository checklistItems,
        IChecklistTemplateRepository templates,
        IDeadlineRepository deadlines,
        IAppointmentRepository appointments,
        IContactRepository contacts,
        INoteRepository notes,
        IExpenseRepository expenses,
        IScheduledNotificationRepository scheduled,
        IClock clock,
        ILogger<BackupService> logger)
    {
        _profiles = profiles;
        _pathways = pathways;
        _userDocuments = userDocuments;
        _definitions = definitions;
        _checklistItems = checklistItems;
        _templates = templates;
        _deadlines = deadlines;
        _appointments = appointments;
        _contacts = contacts;
        _notes = notes;
        _expenses = expenses;
        _scheduled = scheduled;
        _clock = clock;
        _logger = logger;
    }

    public async Task<string> ExportToJsonAsync(CancellationToken cancellationToken = default)
    {
        var profile = await _profiles.GetCurrentAsync(cancellationToken).ConfigureAwait(false);

        var pathwayKey = profile?.PathwayId is { } pathwayId
            ? (await _pathways.GetByIdAsync(pathwayId, cancellationToken).ConfigureAwait(false))?.Key
            : null;

        var definitions = await _definitions.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var definitionKeys = definitions.ToDictionary(d => d.Id, d => d.Key);

        var templates = await _templates.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var templateKeys = templates.ToDictionary(t => t.Id, t => t.Key);

        var userDocuments = await _userDocuments.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var checklistItems = await _checklistItems.GetAllAsync(cancellationToken).ConfigureAwait(false);

        var payload = new BackupPayload
        {
            ExportedAt = _clock.UtcNow,
            Profile = profile,
            PathwayKey = pathwayKey,
            Documents = userDocuments
                .Where(d => definitionKeys.ContainsKey(d.DocumentDefinitionId))
                .Select(d => new BackupDocument
                {
                    DefinitionKey = definitionKeys[d.DocumentDefinitionId],
                    Document = d
                })
                .ToList(),
            Checklist = checklistItems
                .Where(i => i.IsCompleted && templateKeys.ContainsKey(i.TemplateId))
                .Select(i => new BackupChecklistItem
                {
                    TemplateKey = templateKeys[i.TemplateId],
                    IsCompleted = i.IsCompleted,
                    CompletedAt = i.CompletedAt
                })
                .ToList(),
            Deadlines = (await _deadlines.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToList(),
            Appointments = (await _appointments.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToList(),
            Contacts = (await _contacts.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToList(),
            Notes = (await _notes.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToList(),
            Expenses = (await _expenses.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToList()
        };

        var records =
            payload.Documents.Count + payload.Checklist.Count + payload.Deadlines.Count +
            payload.Appointments.Count + payload.Contacts.Count + payload.Notes.Count + payload.Expenses.Count;

        _logger.LogInformation("Exported {Count} user records.", records);

        return JsonSerializer.Serialize(payload, SerializerOptions);
    }

    public async Task<BackupResult> ImportFromJsonAsync(
        string json,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return BackupResult.Failed(LocalizationKeys.Error_ImportFailed);
        }

        BackupPayload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<BackupPayload>(json, SerializerOptions);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "An import file could not be parsed.");
            return BackupResult.Failed(LocalizationKeys.Error_ImportFailed);
        }

        if (payload is null || payload.FormatVersion > BackupPayload.CurrentFormatVersion)
        {
            return BackupResult.Failed(LocalizationKeys.Error_ImportFailed);
        }

        var restored = 0;

        var definitions = await _definitions.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var definitionIds = definitions.ToDictionary(d => d.Key, d => d.Id, StringComparer.Ordinal);

        var templates = await _templates.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var templateIds = templates.ToDictionary(t => t.Key, t => t.Id, StringComparer.Ordinal);

        if (payload.Profile is { } profile)
        {
            var pathwayId = payload.PathwayKey is { } key
                ? (await _pathways.GetByKeyAsync(key, cancellationToken).ConfigureAwait(false))?.Id
                : null;

            var existing = await _profiles.GetCurrentAsync(cancellationToken).ConfigureAwait(false);

            profile.Id = existing?.Id ?? 0;
            profile.PathwayId = pathwayId ?? profile.PathwayId;
            profile.UpdatedAt = _clock.UtcNow;

            await _profiles.SaveAsync(profile, cancellationToken).ConfigureAwait(false);
            restored++;
        }

        foreach (var entry in payload.Documents)
        {
            if (entry.Document is not { } document
                || !definitionIds.TryGetValue(entry.DefinitionKey, out var definitionId))
            {
                continue;
            }

            var existing = await _userDocuments
                .GetByDefinitionAsync(definitionId, cancellationToken)
                .ConfigureAwait(false);

            document.Id = existing?.Id ?? 0;
            document.DocumentDefinitionId = definitionId;
            document.UpdatedAt = _clock.UtcNow;

            if (document.Id == 0)
            {
                await _userDocuments.InsertAsync(document, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _userDocuments.UpdateAsync(document, cancellationToken).ConfigureAwait(false);
            }

            restored++;
        }

        foreach (var entry in payload.Checklist)
        {
            if (!templateIds.TryGetValue(entry.TemplateKey, out var templateId))
            {
                continue;
            }

            var item = await _checklistItems
                .GetByTemplateAsync(templateId, cancellationToken)
                .ConfigureAwait(false);

            if (item is null)
            {
                continue;
            }

            item.IsCompleted = entry.IsCompleted;
            item.CompletedAt = entry.CompletedAt;
            item.UpdatedAt = _clock.UtcNow;

            await _checklistItems.UpdateAsync(item, cancellationToken).ConfigureAwait(false);
            restored++;
        }

        restored += await RestoreAsync(payload.Deadlines, _deadlines, cancellationToken).ConfigureAwait(false);
        restored += await RestoreAsync(payload.Appointments, _appointments, cancellationToken).ConfigureAwait(false);
        restored += await RestoreAsync(payload.Contacts, _contacts, cancellationToken).ConfigureAwait(false);
        restored += await RestoreAsync(payload.Notes, _notes, cancellationToken).ConfigureAwait(false);
        restored += await RestoreAsync(payload.Expenses, _expenses, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Imported {Count} user records.", restored);

        return BackupResult.Ok(restored);
    }

    public async Task<int> DeleteAllUserDataAsync(CancellationToken cancellationToken = default)
    {
        var deleted = 0;

        deleted += await _userDocuments.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _checklistItems.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _deadlines.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _appointments.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _contacts.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _notes.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _expenses.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _scheduled.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        deleted += await _profiles.DeleteAllAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Deleted {Count} user records at the request of the user.", deleted);

        return deleted;
    }

    /// <summary>
    /// Restores rows that carry no cross reference. Identifiers are cleared so the
    /// rows are inserted fresh rather than colliding with whatever is there.
    /// </summary>
    private static async Task<int> RestoreAsync<T>(
        IReadOnlyList<T> items,
        IRepository<T> repository,
        CancellationToken cancellationToken) where T : class, new()
    {
        var restored = 0;

        foreach (var item in items)
        {
            var idProperty = typeof(T).GetProperty("Id");

            if (idProperty is not null && idProperty.CanWrite)
            {
                idProperty.SetValue(item, 0);
            }

            await repository.InsertAsync(item, cancellationToken).ConfigureAwait(false);
            restored++;
        }

        return restored;
    }
}
