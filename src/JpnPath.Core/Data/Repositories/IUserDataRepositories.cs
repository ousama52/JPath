using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Repositories;

public interface IUserProfileRepository : IRepository<UserProfile>
{
    /// <summary>Returns the single local profile, or null before onboarding.</summary>
    Task<UserProfile?> GetCurrentAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(UserProfile profile, CancellationToken cancellationToken = default);
}

public interface IChecklistRepository : IRepository<ChecklistItem>
{
    Task<IReadOnlyList<ChecklistItem>> GetByPathwayAsync(
        int pathwayId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChecklistItem>> GetByStageAsync(
        int stageId,
        CancellationToken cancellationToken = default);

    Task<ChecklistItem?> GetByTemplateAsync(
        int templateId,
        CancellationToken cancellationToken = default);
}

public interface IUserDocumentRepository : IRepository<UserDocument>
{
    Task<UserDocument?> GetByDefinitionAsync(
        int documentDefinitionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserDocument>> GetByStatusAsync(
        DocumentStatus status,
        CancellationToken cancellationToken = default);
}

public interface IDeadlineRepository : IRepository<Deadline>
{
    Task<IReadOnlyList<Deadline>> GetActiveAsync(CancellationToken cancellationToken = default);

    Task<Deadline?> GetBySystemKeyAsync(string systemKey, CancellationToken cancellationToken = default);
}

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<IReadOnlyList<Appointment>> GetUpcomingAsync(
        DateTimeOffset from,
        CancellationToken cancellationToken = default);
}

public interface IContactRepository : IRepository<Contact>
{
    Task<IReadOnlyList<Contact>> GetEmergencyContactsAsync(CancellationToken cancellationToken = default);
}

public interface INoteRepository : IRepository<UserNote>
{
    Task<IReadOnlyList<UserNote>> GetByRelatedEntityAsync(
        string relatedEntity,
        CancellationToken cancellationToken = default);
}

public interface IExpenseRepository : IRepository<ExpenseEntry>
{
    Task<IReadOnlyList<ExpenseEntry>> GetByPeriodAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}

public interface IScheduledNotificationRepository : IRepository<ScheduledNotification>
{
    Task<ScheduledNotification?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScheduledNotification>> GetPendingAsync(
        DateTimeOffset upTo,
        CancellationToken cancellationToken = default);
}

public interface ISettingsRepository
{
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);

    Task SetAsync(string key, string value, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AppSetting>> GetAllAsync(CancellationToken cancellationToken = default);
}
