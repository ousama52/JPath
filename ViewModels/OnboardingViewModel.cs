using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>
/// Collects only the answers the requirement engine actually uses. Every question
/// accepts "I do not know", and choosing it is not treated as a failure: the
/// checklist then says which answers are still needed.
/// </summary>
public sealed partial class OnboardingViewModel : BaseViewModel
{
    /// <summary>The wizard steps, zero based.</summary>
    public const int StepCount = 5;

    private readonly IUserProfileService _profiles;
    private readonly IPathwayRepository _pathways;
    private readonly IAppNavigation _navigation;

    private UserProfile _profile = new();

    public OnboardingViewModel(
        IUserProfileService profiles,
        IPathwayRepository pathways,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<OnboardingViewModel> logger)
        : base(localization, logger)
    {
        _profiles = profiles;
        _pathways = pathways;
        _navigation = navigation;

        DisplayName = string.Empty;
        CurrentLocation = string.Empty;
        DestinationInJapan = string.Empty;
        WorkExperienceYearsText = string.Empty;
        TargetArrivalDate = DateTime.Today.AddMonths(3);

        EmployerCategories = EnumOptions.Create<EmployerCategory>(localization);
        EmploymentTypes = EnumOptions.Create<EmploymentType>(localization);

        // "Not selected" is not something the user should be asked to choose.
        Phases = EnumOptions.Create(
            localization,
            Enum.GetValues<PreparationPhase>().Where(p => p != PreparationPhase.Unknown));

        DegreeAnswers = EnumOptions.Create<TriState>(localization);
        QualificationAnswers = EnumOptions.Create<TriState>(localization);
        LanguageCertificateAnswers = EnumOptions.Create<TriState>(localization);
        LanguageWorkAnswers = EnumOptions.Create<TriState>(localization);

        SelectedEmployerCategory = EnumOptions.Find(EmployerCategories, EmployerCategory.Unknown);
        SelectedEmploymentType = EnumOptions.Find(EmploymentTypes, EmploymentType.Unknown);
        SelectedPhase = EnumOptions.Find(Phases, PreparationPhase.Preparation);
        HasDegree = EnumOptions.Find(DegreeAnswers, TriState.Unknown);
        HasQualification = EnumOptions.Find(QualificationAnswers, TriState.Unknown);
        HasLanguageCertificate = EnumOptions.Find(LanguageCertificateAnswers, TriState.Unknown);
        IsLanguageWork = EnumOptions.Find(LanguageWorkAnswers, TriState.Unknown);
    }

    public ObservableCollection<VisaPathway> Pathways { get; } = [];

    public ObservableCollection<EnumOption<EmployerCategory>> EmployerCategories { get; }

    public ObservableCollection<EnumOption<EmploymentType>> EmploymentTypes { get; }

    public ObservableCollection<EnumOption<PreparationPhase>> Phases { get; }

    public ObservableCollection<EnumOption<TriState>> DegreeAnswers { get; }

    public ObservableCollection<EnumOption<TriState>> QualificationAnswers { get; }

    public ObservableCollection<EnumOption<TriState>> LanguageCertificateAnswers { get; }

    public ObservableCollection<EnumOption<TriState>> LanguageWorkAnswers { get; }

    [ObservableProperty]
    public partial int StepIndex { get; set; }

    [ObservableProperty]
    public partial string DisplayName { get; set; }

    [ObservableProperty]
    public partial string CurrentLocation { get; set; }

    [ObservableProperty]
    public partial string DestinationInJapan { get; set; }

    [ObservableProperty]
    public partial VisaPathway? SelectedPathway { get; set; }

    [ObservableProperty]
    public partial EnumOption<EmployerCategory>? SelectedEmployerCategory { get; set; }

    [ObservableProperty]
    public partial EnumOption<EmploymentType>? SelectedEmploymentType { get; set; }

    [ObservableProperty]
    public partial EnumOption<PreparationPhase>? SelectedPhase { get; set; }

    [ObservableProperty]
    public partial EnumOption<TriState>? HasDegree { get; set; }

    [ObservableProperty]
    public partial EnumOption<TriState>? HasQualification { get; set; }

    [ObservableProperty]
    public partial EnumOption<TriState>? HasLanguageCertificate { get; set; }

    [ObservableProperty]
    public partial EnumOption<TriState>? IsLanguageWork { get; set; }

    [ObservableProperty]
    public partial string WorkExperienceYearsText { get; set; }

    [ObservableProperty]
    public partial DateTime TargetArrivalDate { get; set; }

    [ObservableProperty]
    public partial bool HasTargetArrivalDate { get; set; }

    [ObservableProperty]
    public partial bool DisclaimerAcknowledged { get; set; }

    [ObservableProperty]
    public partial bool IsFinished { get; set; }

    public bool IsFirstStep => StepIndex == 0;

    public bool IsLastStep => StepIndex >= StepCount - 1;

    /// <summary>The user must acknowledge the disclaimer before the checklist appears.</summary>
    public bool CanFinish => DisclaimerAcknowledged;

    public string StepText => $"{StepIndex + 1} / {StepCount}";

    public override async Task OnAppearingAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoaded)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                var available = await _pathways.GetAvailableAsync(cancellationToken).ConfigureAwait(true);

                Pathways.Clear();

                foreach (var pathway in available)
                {
                    Pathways.Add(pathway);
                }

                _profile = await _profiles.GetOrCreateAsync(cancellationToken).ConfigureAwait(true);

                ApplyProfileToForm(_profile);

                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private void NextStep()
    {
        if (IsLastStep)
        {
            return;
        }

        StepIndex++;
    }

    /// <summary>
    /// Back moves one step earlier, and on the first step it leaves onboarding
    /// altogether. A button that visibly does nothing is worse than no button.
    /// </summary>
    [RelayCommand]
    private async Task PreviousStepAsync()
    {
        if (!IsFirstStep)
        {
            StepIndex--;
            return;
        }

        await _navigation.GoBackAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ChangeLanguageAsync(AppLanguage language)
    {
        await RunGuardedAsync(
            async () =>
            {
                await Localization.SetLanguageAsync(language).ConfigureAwait(true);

                // The option labels are fixed strings, so they are rebuilt rather
                // than merely re-notified. The current choice is carried across.
                SelectedEmployerCategory = EnumOptions.Refresh(
                    EmployerCategories, Localization, SelectedEmployerCategory?.Value);

                SelectedEmploymentType = EnumOptions.Refresh(
                    EmploymentTypes, Localization, SelectedEmploymentType?.Value);

                SelectedPhase = EnumOptions.Refresh(Phases, Localization, SelectedPhase?.Value);

                HasDegree = EnumOptions.Refresh(DegreeAnswers, Localization, HasDegree?.Value);
                HasQualification = EnumOptions.Refresh(QualificationAnswers, Localization, HasQualification?.Value);
                HasLanguageCertificate = EnumOptions.Refresh(
                    LanguageCertificateAnswers, Localization, HasLanguageCertificate?.Value);
                IsLanguageWork = EnumOptions.Refresh(LanguageWorkAnswers, Localization, IsLanguageWork?.Value);

                // Labels declared in XAML read from the resource manager directly,
                // so telling the view everything changed refreshes the rest.
                OnPropertyChanged(string.Empty);
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanFinish))]
    private async Task FinishAsync(CancellationToken cancellationToken)
    {
        var saved = await RunGuardedAsync(
            async () =>
            {
                ApplyFormToProfile(_profile);

                var validation = _profiles.Validate(_profile);

                if (!validation.IsValid)
                {
                    ShowValidationErrors(validation);
                    return;
                }

                await _profiles.CompleteOnboardingAsync(_profile, cancellationToken).ConfigureAwait(true);

                IsFinished = true;
            },
            LocalizationKeys.Error_SaveProfile,
            cancellationToken).ConfigureAwait(true);

        if (saved && IsFinished)
        {
            // The profile is stored, so there is nothing to lose by rebuilding the
            // shell, and it leaves the tab titles in the language just chosen.
            await _navigation.RestartShellAsync().ConfigureAwait(true);
        }
    }

    private void ApplyProfileToForm(UserProfile profile)
    {
        DisplayName = profile.DisplayName;
        CurrentLocation = profile.CurrentLocation;
        DestinationInJapan = profile.DestinationInJapan;

        SelectedPathway = Pathways.FirstOrDefault(p => p.Id == profile.PathwayId) ?? Pathways.FirstOrDefault();

        SelectedEmployerCategory = EnumOptions.Find(EmployerCategories, profile.EmployerCategory);
        SelectedEmploymentType = EnumOptions.Find(EmploymentTypes, profile.EmploymentType);

        SelectedPhase = EnumOptions.Find(
            Phases,
            profile.CurrentPhase == PreparationPhase.Unknown
                ? PreparationPhase.Preparation
                : profile.CurrentPhase);

        HasDegree = EnumOptions.Find(DegreeAnswers, profile.HasUniversityDegree);
        HasQualification = EnumOptions.Find(QualificationAnswers, profile.HasProfessionalQualification);
        HasLanguageCertificate = EnumOptions.Find(
            LanguageCertificateAnswers, profile.HasJapaneseLanguageCertificate);
        IsLanguageWork = EnumOptions.Find(LanguageWorkAnswers, profile.IsLanguageRelatedOccupation);

        WorkExperienceYearsText = profile.RelevantWorkExperienceYears < 0
            ? string.Empty
            : profile.RelevantWorkExperienceYears.ToString(Localization.CurrentCulture);

        HasTargetArrivalDate = profile.TargetArrivalDate.HasValue;

        TargetArrivalDate = profile.TargetArrivalDate.HasValue
            ? JapanTime.ToJapan(profile.TargetArrivalDate.Value).DateTime
            : DateTime.Today.AddMonths(3);

        DisclaimerAcknowledged = profile.DisclaimerAcknowledged;
    }

    private void ApplyFormToProfile(UserProfile profile)
    {
        profile.DisplayName = DisplayName?.Trim() ?? string.Empty;
        profile.CurrentLocation = CurrentLocation?.Trim() ?? string.Empty;
        profile.DestinationInJapan = DestinationInJapan?.Trim() ?? string.Empty;
        profile.PathwayId = SelectedPathway?.Id ?? profile.PathwayId;

        profile.EmployerCategory = SelectedEmployerCategory?.Value ?? EmployerCategory.Unknown;
        profile.EmploymentType = SelectedEmploymentType?.Value ?? EmploymentType.Unknown;
        profile.CurrentPhase = SelectedPhase?.Value ?? PreparationPhase.Preparation;

        profile.HasUniversityDegree = HasDegree?.Value ?? TriState.Unknown;
        profile.HasProfessionalQualification = HasQualification?.Value ?? TriState.Unknown;
        profile.HasJapaneseLanguageCertificate = HasLanguageCertificate?.Value ?? TriState.Unknown;
        profile.IsLanguageRelatedOccupation = IsLanguageWork?.Value ?? TriState.Unknown;

        profile.PreferredLanguage = Localization.CurrentLanguage;
        profile.DisclaimerAcknowledged = DisclaimerAcknowledged;

        // A blank answer stays unknown rather than becoming zero years.
        profile.RelevantWorkExperienceYears =
            int.TryParse(WorkExperienceYearsText, out var years) && years >= 0
                ? years
                : -1;

        profile.TargetArrivalDate = HasTargetArrivalDate
            ? JapanTime.FromJapanDate(DateOnly.FromDateTime(TargetArrivalDate))
            : null;
    }

    partial void OnStepIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsFirstStep));
        OnPropertyChanged(nameof(IsLastStep));
        OnPropertyChanged(nameof(StepText));
    }

    partial void OnDisclaimerAcknowledgedChanged(bool value)
    {
        OnPropertyChanged(nameof(CanFinish));
        FinishCommand.NotifyCanExecuteChanged();
    }
}
