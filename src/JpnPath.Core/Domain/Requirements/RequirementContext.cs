using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Domain.Requirements;

/// <summary>
/// The set of facts about a user that requirement conditions are evaluated
/// against. Facts the user has not answered resolve to <c>null</c>, which the
/// evaluator reports as ConfirmWithAuthority rather than guessing.
/// </summary>
public sealed class RequirementContext
{
    private readonly Dictionary<string, string?> _facts;

    private RequirementContext(Dictionary<string, string?> facts)
    {
        _facts = facts;
    }

    /// <summary>The date the evaluation is performed for, used for effective dates.</summary>
    public DateTimeOffset EvaluatedAt { get; private init; } = DateTimeOffset.UtcNow;

    public int? PathwayId { get; private init; }

    public PreparationPhase CurrentPhase { get; private init; } = PreparationPhase.Unknown;

    public static RequirementContext FromProfile(UserProfile profile, DateTimeOffset? evaluatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var facts = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            [RequirementAttributes.EmployerCategory] =
                profile.EmployerCategory == EmployerCategory.Unknown
                    ? null
                    : ((int)profile.EmployerCategory).ToString(),

            [RequirementAttributes.EmploymentType] =
                profile.EmploymentType == EmploymentType.Unknown
                    ? null
                    : profile.EmploymentType.ToString(),

            [RequirementAttributes.CurrentPhase] = profile.CurrentPhase.ToString(),

            [RequirementAttributes.Nationality] =
                string.IsNullOrWhiteSpace(profile.Nationality) ? null : profile.Nationality,

            [RequirementAttributes.HasUniversityDegree] = FromTriState(profile.HasUniversityDegree),
            [RequirementAttributes.HasProfessionalQualification] = FromTriState(profile.HasProfessionalQualification),
            [RequirementAttributes.HasJapaneseLanguageCertificate] = FromTriState(profile.HasJapaneseLanguageCertificate),
            [RequirementAttributes.IsLanguageRelatedOccupation] = FromTriState(profile.IsLanguageRelatedOccupation),
            [RequirementAttributes.HasJapaneseSpouseOrDependents] = FromTriState(profile.HasJapaneseSpouseOrDependents),

            [RequirementAttributes.RelevantWorkExperienceYears] =
                profile.RelevantWorkExperienceYears < 0
                    ? null
                    : profile.RelevantWorkExperienceYears.ToString()
        };

        return new RequirementContext(facts)
        {
            EvaluatedAt = evaluatedAt ?? DateTimeOffset.UtcNow,
            PathwayId = profile.PathwayId,
            CurrentPhase = profile.CurrentPhase
        };
    }

    /// <summary>Builds a context directly from facts. Intended for tests.</summary>
    public static RequirementContext FromFacts(
        IDictionary<string, string?> facts,
        DateTimeOffset? evaluatedAt = null,
        int? pathwayId = null,
        PreparationPhase currentPhase = PreparationPhase.Unknown)
    {
        ArgumentNullException.ThrowIfNull(facts);

        return new RequirementContext(new Dictionary<string, string?>(facts, StringComparer.OrdinalIgnoreCase))
        {
            EvaluatedAt = evaluatedAt ?? DateTimeOffset.UtcNow,
            PathwayId = pathwayId,
            CurrentPhase = currentPhase
        };
    }

    /// <summary>
    /// Returns the value of a fact, or null when the user has not answered or the
    /// attribute is not recognised.
    /// </summary>
    public string? GetValue(string attribute)
    {
        if (string.IsNullOrWhiteSpace(attribute))
        {
            return null;
        }

        return _facts.TryGetValue(attribute, out var value) ? value : null;
    }

    public bool IsKnown(string attribute) => !string.IsNullOrWhiteSpace(GetValue(attribute));

    private static string? FromTriState(TriState value) => value switch
    {
        TriState.Yes => "true",
        TriState.No => "false",
        _ => null
    };
}
