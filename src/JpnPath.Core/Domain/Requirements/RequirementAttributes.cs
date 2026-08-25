namespace JpnPath.Core.Domain.Requirements;

/// <summary>
/// The names a <see cref="DocumentCondition"/> may test. Keeping them in one
/// place stops conditions from drifting into magic strings.
/// </summary>
public static class RequirementAttributes
{
    public const string EmployerCategory = "EmployerCategory";
    public const string EmploymentType = "EmploymentType";
    public const string CurrentPhase = "CurrentPhase";
    public const string Nationality = "Nationality";
    public const string HasUniversityDegree = "HasUniversityDegree";
    public const string HasProfessionalQualification = "HasProfessionalQualification";
    public const string HasJapaneseLanguageCertificate = "HasJapaneseLanguageCertificate";
    public const string IsLanguageRelatedOccupation = "IsLanguageRelatedOccupation";
    public const string HasJapaneseSpouseOrDependents = "HasJapaneseSpouseOrDependents";
    public const string RelevantWorkExperienceYears = "RelevantWorkExperienceYears";

    public static readonly string[] All =
    [
        EmployerCategory,
        EmploymentType,
        CurrentPhase,
        Nationality,
        HasUniversityDegree,
        HasProfessionalQualification,
        HasJapaneseLanguageCertificate,
        IsLanguageRelatedOccupation,
        HasJapaneseSpouseOrDependents,
        RelevantWorkExperienceYears
    ];
}
