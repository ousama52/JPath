using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Data.Seed;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

public sealed class UserProfileService : IUserProfileService
{
    private readonly IUserProfileRepository _profiles;
    private readonly IPathwayRepository _pathways;
    private readonly IChecklistService _checklist;
    private readonly IDeadlineService _deadlines;
    private readonly INotificationService _notifications;
    private readonly IClock _clock;
    private readonly ILogger<UserProfileService> _logger;

    public UserProfileService(
        IUserProfileRepository profiles,
        IPathwayRepository pathways,
        IChecklistService checklist,
        IDeadlineService deadlines,
        INotificationService notifications,
        IClock clock,
        ILogger<UserProfileService> logger)
    {
        _profiles = profiles;
        _pathways = pathways;
        _checklist = checklist;
        _deadlines = deadlines;
        _notifications = notifications;
        _clock = clock;
        _logger = logger;
    }

    public Task<UserProfile?> GetAsync(CancellationToken cancellationToken = default) =>
        _profiles.GetCurrentAsync(cancellationToken);

    public async Task<UserProfile> GetOrCreateAsync(CancellationToken cancellationToken = default)
    {
        var existing = await _profiles.GetCurrentAsync(cancellationToken).ConfigureAwait(false);

        if (existing is not null)
        {
            return existing;
        }

        // Default to the one pathway that is implemented end to end.
        var pathway = await _pathways
            .GetByKeyAsync(SeedKeys.Pathways.Gijinkoku, cancellationToken)
            .ConfigureAwait(false);

        return new UserProfile
        {
            PathwayId = pathway?.Id,
            CreatedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow
        };
    }

    public async Task<ValidationResult> SaveAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var validation = Validate(profile);

        if (!validation.IsValid)
        {
            return validation;
        }

        await _profiles.SaveAsync(profile, cancellationToken).ConfigureAwait(false);

        // Nothing identifying is logged: the display name and location are personal.
        _logger.LogInformation(
            "Profile saved. PathwayId: {PathwayId}, phase: {Phase}, employerCategory: {Category}.",
            profile.PathwayId,
            profile.CurrentPhase,
            profile.EmployerCategory);

        return ValidationResult.Success;
    }

    public async Task<ChecklistGenerationResult> CompleteOnboardingAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        profile.OnboardingCompleted = true;

        var validation = await SaveAsync(profile, cancellationToken).ConfigureAwait(false);

        if (!validation.IsValid)
        {
            throw new InvalidOperationException("The profile could not be saved.");
        }

        var result = await _checklist.GenerateAsync(profile, cancellationToken).ConfigureAwait(false);

        await _deadlines
            .SyncDocumentExpiryDeadlinesAsync(profile, cancellationToken)
            .ConfigureAwait(false);

        await _notifications.RescheduleAllAsync(cancellationToken).ConfigureAwait(false);

        return result;
    }

    public ValidationResult Validate(UserProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var errors = new List<string>();

        if (profile.RelevantWorkExperienceYears is < -1 or > 80)
        {
            errors.Add(Localization.LocalizationKeys.Validation_AmountPositive);
        }

        // Everything else is deliberately permissive: the profile allows
        // "I do not know" for each question, so there is nothing to force.
        return errors.Count == 0 ? ValidationResult.Success : new ValidationResult { Errors = errors };
    }
}
