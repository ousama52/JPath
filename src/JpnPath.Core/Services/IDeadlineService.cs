using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

/// <summary>A deadline together with the state derived from today in Japan.</summary>
public sealed record DeadlineView
{
    public required Deadline Deadline { get; init; }

    public required DeadlineStatus Status { get; init; }

    /// <summary>Whole Japanese calendar days until the due date. Negative when overdue.</summary>
    public required int DaysRemaining { get; init; }

    public bool IsReminderDue { get; init; }
}

public interface IDeadlineService
{
    Task<IReadOnlyList<DeadlineView>> GetActiveAsync(CancellationToken cancellationToken = default);

    Task<ValidationResult> SaveAsync(Deadline deadline, CancellationToken cancellationToken = default);

    Task CompleteAsync(int deadlineId, CancellationToken cancellationToken = default);

    Task CancelAsync(int deadlineId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int deadlineId, CancellationToken cancellationToken = default);

    ValidationResult Validate(Deadline deadline);

    /// <summary>Computes the status of a deadline against a given instant.</summary>
    DeadlineStatus EvaluateStatus(Deadline deadline, DateTimeOffset now);

    /// <summary>
    /// Creates or updates the deadlines the app derives from document expiry dates.
    /// System deadlines are keyed so this stays idempotent, and user created
    /// deadlines are never touched.
    /// </summary>
    Task<int> SyncDocumentExpiryDeadlinesAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);
}
