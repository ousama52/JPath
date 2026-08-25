using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Repositories;

public sealed class UserProfileRepository(IAppDatabase database)
    : SqliteRepository<UserProfile>(database), IUserProfileRepository
{
    public async Task<UserProfile?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.OrderBy(p => p.Id).FirstOrDefault();
    }

    public async Task SaveAsync(UserProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        profile.UpdatedAt = DateTimeOffset.UtcNow;

        if (profile.Id == 0)
        {
            await InsertAsync(profile, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await UpdateAsync(profile, cancellationToken).ConfigureAwait(false);
        }
    }
}

public sealed class ChecklistRepository(IAppDatabase database)
    : SqliteRepository<ChecklistItem>(database), IChecklistRepository
{
    public async Task<IReadOnlyList<ChecklistItem>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(i => i.PathwayId == pathwayId, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(i => i.SortOrder).ToList();
    }

    public async Task<IReadOnlyList<ChecklistItem>> GetByStageAsync(
        int stageId,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(i => i.StageId == stageId, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(i => i.SortOrder).ToList();
    }

    public Task<ChecklistItem?> GetByTemplateAsync(
        int templateId,
        CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(i => i.TemplateId == templateId, cancellationToken);
}

public sealed class UserDocumentRepository(IAppDatabase database)
    : SqliteRepository<UserDocument>(database), IUserDocumentRepository
{
    public Task<UserDocument?> GetByDefinitionAsync(
        int documentDefinitionId,
        CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(d => d.DocumentDefinitionId == documentDefinitionId, cancellationToken);

    public Task<IReadOnlyList<UserDocument>> GetByStatusAsync(
        DocumentStatus status,
        CancellationToken cancellationToken = default) =>
        QueryAsync(d => d.Status == status, cancellationToken);
}

public sealed class DeadlineRepository(IAppDatabase database)
    : SqliteRepository<Deadline>(database), IDeadlineRepository
{
    public async Task<IReadOnlyList<Deadline>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            d => d.Status != DeadlineStatus.Completed && d.Status != DeadlineStatus.Cancelled,
            cancellationToken).ConfigureAwait(false);

        return items.OrderBy(d => d.DueDate).ToList();
    }

    public Task<Deadline?> GetBySystemKeyAsync(string systemKey, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(d => d.SystemKey == systemKey, cancellationToken);
}

public sealed class AppointmentRepository(IAppDatabase database)
    : SqliteRepository<Appointment>(database), IAppointmentRepository
{
    public async Task<IReadOnlyList<Appointment>> GetUpcomingAsync(
        DateTimeOffset from,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(a => a.ScheduledAt >= from, cancellationToken).ConfigureAwait(false);
        return items.OrderBy(a => a.ScheduledAt).ToList();
    }
}

public sealed class ContactRepository(IAppDatabase database)
    : SqliteRepository<Contact>(database), IContactRepository
{
    public Task<IReadOnlyList<Contact>> GetEmergencyContactsAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(c => c.IsEmergencyContact, cancellationToken);
}

public sealed class NoteRepository(IAppDatabase database)
    : SqliteRepository<UserNote>(database), INoteRepository
{
    public async Task<IReadOnlyList<UserNote>> GetByRelatedEntityAsync(
        string relatedEntity,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(n => n.RelatedEntity == relatedEntity, cancellationToken).ConfigureAwait(false);
        return items.OrderByDescending(n => n.UpdatedAt).ToList();
    }
}

public sealed class ExpenseRepository(IAppDatabase database)
    : SqliteRepository<ExpenseEntry>(database), IExpenseRepository
{
    public async Task<IReadOnlyList<ExpenseEntry>> GetByPeriodAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            e => e.SpentOn >= from && e.SpentOn <= to,
            cancellationToken).ConfigureAwait(false);

        return items.OrderByDescending(e => e.SpentOn).ToList();
    }
}

public sealed class ScheduledNotificationRepository(IAppDatabase database)
    : SqliteRepository<ScheduledNotification>(database), IScheduledNotificationRepository
{
    public Task<ScheduledNotification?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        FirstOrDefaultAsync(n => n.Key == key, cancellationToken);

    public async Task<IReadOnlyList<ScheduledNotification>> GetPendingAsync(
        DateTimeOffset upTo,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            n => !n.IsDelivered && !n.IsCancelled && n.ScheduledFor <= upTo,
            cancellationToken).ConfigureAwait(false);

        return items.OrderBy(n => n.ScheduledFor).ToList();
    }
}

public sealed class SettingsRepository(IAppDatabase database) : ISettingsRepository
{
    private readonly IAppDatabase _database = database ?? throw new ArgumentNullException(nameof(database));

    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var connection = await _database.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var setting = await connection.FindAsync<AppSetting>(key).ConfigureAwait(false);
        return setting?.Value;
    }

    public async Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("A setting key is required.", nameof(key));
        }

        var connection = await _database.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        await connection.InsertOrReplaceAsync(new AppSetting
        {
            Key = key,
            Value = value ?? string.Empty,
            UpdatedAt = DateTimeOffset.UtcNow
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AppSetting>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var connection = await _database.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.Table<AppSetting>().ToListAsync().ConfigureAwait(false);
    }
}
