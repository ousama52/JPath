using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// The local profile. Only information the application genuinely needs is stored.
/// No passport number, residence card number or banking data is collected.
/// </summary>
[Table("UserProfile")]
public class UserProfile
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(120)]
    public string DisplayName { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Nationality { get; set; } = "Myanmar";

    [MaxLength(80)]
    public string CurrentCountry { get; set; } = "Myanmar";

    [MaxLength(120)]
    public string CurrentLocation { get; set; } = string.Empty;

    [MaxLength(120)]
    public string DestinationInJapan { get; set; } = string.Empty;

    public int? PathwayId { get; set; }

    public EmployerCategory EmployerCategory { get; set; } = EmployerCategory.Unknown;

    public EmploymentType EmploymentType { get; set; } = EmploymentType.Unknown;

    public PreparationPhase CurrentPhase { get; set; } = PreparationPhase.Preparation;

    public TriState HasUniversityDegree { get; set; } = TriState.Unknown;

    public TriState HasProfessionalQualification { get; set; } = TriState.Unknown;

    public TriState HasJapaneseLanguageCertificate { get; set; } = TriState.Unknown;

    public TriState IsLanguageRelatedOccupation { get; set; } = TriState.Unknown;

    public TriState HasJapaneseSpouseOrDependents { get; set; } = TriState.Unknown;

    /// <summary>Years of relevant professional experience. Negative means unknown.</summary>
    public int RelevantWorkExperienceYears { get; set; } = -1;

    public DateTimeOffset? TargetArrivalDate { get; set; }

    public AppLanguage PreferredLanguage { get; set; } = AppLanguage.English;

    public bool OnboardingCompleted { get; set; }

    public bool DisclaimerAcknowledged { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
