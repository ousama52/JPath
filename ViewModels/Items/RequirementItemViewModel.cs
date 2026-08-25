using CommunityToolkit.Mvvm.ComponentModel;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;

namespace JPN_Path.ViewModels.Items;

/// <summary>
/// A document requirement shaped for display. Shows the official Japanese name
/// alongside the localized name, as the project rules require, and never claims a
/// requirement is settled when the source says otherwise.
/// </summary>
public sealed partial class RequirementItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;

    public RequirementItemViewModel(
        ResolvedRequirement requirement,
        DocumentHealth health,
        ILocalizationService localization)
    {
        Requirement = requirement ?? throw new ArgumentNullException(nameof(requirement));
        Health = health ?? throw new ArgumentNullException(nameof(health));
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));
    }

    public ResolvedRequirement Requirement { get; }

    public DocumentHealth Health { get; }

    public DocumentDefinition Definition => Requirement.Definition;

    public int DocumentDefinitionId => Definition.Id;

    /// <summary>The official Japanese name. Always shown, never replaced.</summary>
    public string JapaneseName => Definition.JapaneseName;

    public string EnglishName => Definition.EnglishName;

    public string BurmeseName => Definition.BurmeseName;

    /// <summary>The name in the language the user chose, falling back to English.</summary>
    public string LocalizedName => _localization.CurrentLanguage switch
    {
        AppLanguage.Japanese => Definition.JapaneseName,
        AppLanguage.Burmese => string.IsNullOrWhiteSpace(Definition.BurmeseName)
            ? Definition.EnglishName
            : Definition.BurmeseName,
        _ => Definition.EnglishName
    };

    /// <summary>
    /// The secondary line. Japanese readers already see the Japanese name as the
    /// title, so they get the English name instead of a duplicate.
    /// </summary>
    public string SecondaryName => _localization.CurrentLanguage == AppLanguage.Japanese
        ? Definition.EnglishName
        : Definition.JapaneseName;

    public string Description => _localization.Get(Definition.DescriptionKey);

    public string Reason => _localization.Get(Requirement.Evaluation.ReasonKey);

    public RequirementLevel Level => Requirement.Level;

    public string LevelText => _localization.GetEnumName(Requirement.Level);

    public string LevelGlyph => Requirement.Level switch
    {
        RequirementLevel.Required => "❗",
        RequirementLevel.Conditional => "❓",
        RequirementLevel.ConfirmWithAuthority => "ℹ",
        RequirementLevel.Recommended => "☆",
        RequirementLevel.Optional => "○",
        _ => "–"
    };

    public string ProvidedByText => _localization.GetEnumName(Definition.ProvidedBy);

    public string StatusText => Requirement.UserDocument is { } document
        ? _localization.GetEnumName(document.Status)
        : _localization.GetEnumName(DocumentStatus.NotStarted);

    public bool NeedsTranslation => Definition.TranslationRequired;

    public bool TranslationReady => Requirement.UserDocument?.TranslationAvailable ?? false;

    public bool OriginalReady => Requirement.UserDocument?.OriginalAvailable ?? false;

    public bool CopyReady => Requirement.UserDocument?.CopyAvailable ?? false;

    public bool NeedsAttention => Health.NeedsAttention;

    public bool SourceNeedsVerification => Requirement.SourceNeedsVerification;

    public string SourceOrganization => Requirement.Source?.Organization ?? string.Empty;

    public string SourceUrl => Requirement.Source?.Url ?? string.Empty;

    public bool HasSource => !string.IsNullOrWhiteSpace(SourceUrl);

    public string MaximumAgeText => Definition.MaximumAgeDays is { } days
        ? _localization.Format(LocalizationKeys.Document_MaximumAge, days)
        : string.Empty;

    public bool HasMaximumAge => Definition.MaximumAgeDays.HasValue;

    /// <summary>Plain-language freshness result, or empty when no limit is stated.</summary>
    public string FreshnessText => Health.Freshness switch
    {
        FreshnessResult.Fresh => _localization.Get(LocalizationKeys.Document_Freshness_Ok),
        FreshnessResult.TooOld => _localization.Format(
            LocalizationKeys.Document_Freshness_TooOld,
            Health.AgeInDays ?? 0,
            Health.MaximumAgeDays ?? 0),
        FreshnessResult.IssueDateMissing => _localization.Get(LocalizationKeys.Document_Freshness_NoIssueDate),
        _ => string.Empty
    };

    public bool HasFreshnessText => !string.IsNullOrEmpty(FreshnessText);

    public string ConditionSummary => string.IsNullOrWhiteSpace(Definition.ConditionSummaryKey)
        ? string.Empty
        : _localization.Get(Definition.ConditionSummaryKey);

    public bool HasConditionSummary => !string.IsNullOrEmpty(ConditionSummary);

    public string AccessibilityDescription => $"{LocalizedName}. {LevelText}. {StatusText}.";
}
