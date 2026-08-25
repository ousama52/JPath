using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

public sealed class DeadlineService : IDeadlineService
{
    /// <summary>Prefix for deadlines the app derives from a document expiry date.</summary>
    private const string ExpirySystemKeyPrefix = "system.document-expiry.";

    /// <summary>How far ahead a document expiry deadline is raised.</summary>
    private const int DefaultExpiryReminderDays = 90;

    private readonly IDeadlineRepository _deadlines;
    private readonly IRequirementService _requirements;
    private readonly ILocalizationService _localization;
    private readonly IClock _clock;
    private readonly ILogger<DeadlineService> _logger;

    public DeadlineService(
        IDeadlineRepository deadlines,
        IRequirementService requirements,
        ILocalizationService localization,
        IClock clock,
        ILogger<DeadlineService> logger)
    {
        _deadlines = deadlines;
        _requirements = requirements;
        _localization = localization;
        _clock = clock;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DeadlineView>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var active = await _deadlines.GetActiveAsync(cancellationToken).ConfigureAwait(false);
        var now = _clock.UtcNow;

        return active
            .Select(d => ToView(d, now))
            .OrderBy(v => v.Deadline.DueDate)
            .ToList();
    }

    public async Task<ValidationResult> SaveAsync(Deadline deadline, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(deadline);

        var validation = Validate(deadline);

        if (!validation.IsValid)
        {
            return validation;
        }

        deadline.Status = EvaluateStatus(deadline, _clock.UtcNow);
        deadline.UpdatedAt = _clock.UtcNow;

        if (deadline.Id == 0)
        {
            deadline.CreatedAt = _clock.UtcNow;
            await _deadlines.InsertAsync(deadline, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _deadlines.UpdateAsync(deadline, cancellationToken).ConfigureAwait(false);
        }

        // The title can name a personal document, so it is not logged.
        _logger.LogInformation(
            "Deadline saved. DeadlineId: {DeadlineId}, status: {Status}.",
            deadline.Id,
            deadline.Status);

        return ValidationResult.Success;
    }

    public Task CompleteAsync(int deadlineId, CancellationToken cancellationToken = default) =>
        SetStatusAsync(deadlineId, DeadlineStatus.Completed, cancellationToken);

    public Task CancelAsync(int deadlineId, CancellationToken cancellationToken = default) =>
        SetStatusAsync(deadlineId, DeadlineStatus.Cancelled, cancellationToken);

    public async Task DeleteAsync(int deadlineId, CancellationToken cancellationToken = default)
    {
        var deadline = await _deadlines.GetByIdAsync(deadlineId, cancellationToken).ConfigureAwait(false);

        if (deadline is null)
        {
            return;
        }

        await _deadlines.DeleteAsync(deadline, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Deadline deleted. DeadlineId: {DeadlineId}.", deadlineId);
    }

    public ValidationResult Validate(Deadline deadline)
    {
        ArgumentNullException.ThrowIfNull(deadline);

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(deadline.Title))
        {
            errors.Add(LocalizationKeys.Validation_TitleRequired);
        }

        if (deadline.DueDate == default)
        {
            errors.Add(LocalizationKeys.Validation_DateRequired);
        }

        if (deadline.ReminderDays is < 0 or > 365)
        {
            errors.Add(LocalizationKeys.Validation_ReminderDaysRange);
        }

        return errors.Count == 0 ? ValidationResult.Success : new ValidationResult { Errors = errors };
    }

    public DeadlineStatus EvaluateStatus(Deadline deadline, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(deadline);

        if (deadline.Status is DeadlineStatus.Completed or DeadlineStatus.Cancelled)
        {
            return deadline.Status;
        }

        var days = JapanTime.DaysUntil(now, deadline.DueDate);

        return days switch
        {
            < 0 => DeadlineStatus.Overdue,
            0 => DeadlineStatus.DueToday,
            _ => DeadlineStatus.Upcoming
        };
    }

    public async Task<int> SyncDocumentExpiryDeadlinesAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var requirements = await _requirements
            .GetRequirementsAsync(profile, cancellationToken)
            .ConfigureAwait(false);

        var changed = 0;

        foreach (var requirement in requirements)
        {
            if (!requirement.Definition.ExpiryApplicable
                || requirement.UserDocument?.ExpiryDate is not { } expiry)
            {
                continue;
            }

            var systemKey = ExpirySystemKeyPrefix + requirement.Definition.Id;
            var existing = await _deadlines
                .GetBySystemKeyAsync(systemKey, cancellationToken)
                .ConfigureAwait(false);

            var title = _localization.Format(
                LocalizationKeys.Notification_DocumentExpiryTitle);

            var name = ResolveDisplayName(requirement.Definition);

            if (existing is null)
            {
                await _deadlines.InsertAsync(
                    new Deadline
                    {
                        Title = name,
                        DueDate = expiry,
                        ReminderDays = DefaultExpiryReminderDays,
                        Status = DeadlineStatus.Upcoming,
                        RelatedDocumentDefinitionId = requirement.Definition.Id,
                        IsSystemGenerated = true,
                        SystemKey = systemKey,
                        Notes = title,
                        CreatedAt = _clock.UtcNow,
                        UpdatedAt = _clock.UtcNow
                    },
                    cancellationToken).ConfigureAwait(false);

                changed++;
                continue;
            }

            // Only system rows are rewritten. A user edit to their own deadline stands.
            if (!existing.IsSystemGenerated)
            {
                continue;
            }

            if (existing.DueDate == expiry && string.Equals(existing.Title, name, StringComparison.Ordinal))
            {
                continue;
            }

            existing.Title = name;
            existing.DueDate = expiry;
            existing.Status = EvaluateStatus(existing, _clock.UtcNow);
            existing.UpdatedAt = _clock.UtcNow;

            await _deadlines.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
            changed++;
        }

        if (changed > 0)
        {
            _logger.LogInformation("Synchronised {Count} document expiry deadlines.", changed);
        }

        return changed;
    }

    private string ResolveDisplayName(DocumentDefinition definition) =>
        _localization.CurrentLanguage switch
        {
            AppLanguage.Japanese => definition.JapaneseName,
            AppLanguage.Burmese => string.IsNullOrWhiteSpace(definition.BurmeseName)
                ? definition.EnglishName
                : definition.BurmeseName,
            _ => definition.EnglishName
        };

    private DeadlineView ToView(Deadline deadline, DateTimeOffset now)
    {
        var days = JapanTime.DaysUntil(now, deadline.DueDate);

        return new DeadlineView
        {
            Deadline = deadline,
            Status = EvaluateStatus(deadline, now),
            DaysRemaining = days,
            IsReminderDue = days <= deadline.ReminderDays
        };
    }

    private async Task SetStatusAsync(
        int deadlineId,
        DeadlineStatus status,
        CancellationToken cancellationToken)
    {
        var deadline = await _deadlines.GetByIdAsync(deadlineId, cancellationToken).ConfigureAwait(false);

        if (deadline is null)
        {
            throw new InvalidOperationException($"Deadline {deadlineId} no longer exists.");
        }

        deadline.Status = status;
        deadline.UpdatedAt = _clock.UtcNow;

        await _deadlines.UpdateAsync(deadline, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Deadline status updated. DeadlineId: {DeadlineId}, status: {Status}.",
            deadlineId,
            status);
    }
}
