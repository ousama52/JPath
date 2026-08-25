using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

/// <summary>
/// Reads and writes the single local profile, and keeps the checklist in step with
/// it. Saving a profile is what triggers regeneration, so the two never drift.
/// </summary>
public interface IUserProfileService
{
    Task<UserProfile?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the profile, creating an empty one if onboarding has not run.</summary>
    Task<UserProfile> GetOrCreateAsync(CancellationToken cancellationToken = default);

    Task<ValidationResult> SaveAsync(UserProfile profile, CancellationToken cancellationToken = default);

    /// <summary>Saves the profile and regenerates the checklist from the new answers.</summary>
    Task<ChecklistGenerationResult> CompleteOnboardingAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);

    ValidationResult Validate(UserProfile profile);
}
