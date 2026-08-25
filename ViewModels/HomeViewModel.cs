using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>
/// The home screen. Everything it shows comes from
/// <see cref="IDashboardService"/>, which is deterministic rule based logic, not a
/// model or a guess.
/// </summary>
public sealed partial class HomeViewModel : BaseViewModel
{
    private readonly IUserProfileService _profiles;
    private readonly IDashboardService _dashboard;
    private readonly IDocumentService _documents;
    private readonly IAppNavigation _navigation;

    public HomeViewModel(
        IUserProfileService profiles,
        IDashboardService dashboard,
        IDocumentService documents,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<HomeViewModel> logger)
        : base(localization, logger)
    {
        _profiles = profiles;
        _dashboard = dashboard;
        _documents = documents;
        _navigation = navigation;
    }

    public ObservableCollection<NextStepDisplay> NextSteps { get; } = [];

    public ObservableCollection<string> Warnings { get; } = [];

    public ObservableCollection<UpcomingDisplay> Upcoming { get; } = [];

    [ObservableProperty]
    public partial int ProgressPercent { get; set; }

    [ObservableProperty]
    public partial double ProgressFraction { get; set; }

    [ObservableProperty]
    public partial string ProgressText { get; set; }

    [ObservableProperty]
    public partial string CurrentPhaseText { get; set; }

    [ObservableProperty]
    public partial bool NeedsOnboarding { get; set; }

    public bool HasWarnings => Warnings.Count > 0;

    public bool HasNextSteps => NextSteps.Count > 0;

    public bool HasUpcoming => Upcoming.Count > 0;

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(cancellationToken);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var profile = await _profiles.GetAsync(cancellationToken).ConfigureAwait(true);

                NeedsOnboarding = profile is null || !profile.OnboardingCompleted;

                if (profile is null)
                {
                    Reset();
                    IsLoaded = true;
                    return;
                }

                // Expiry is a date based fact, so it is refreshed when the screen opens
                // rather than only when the user edits something.
                await _documents.RefreshExpiredAsync(cancellationToken).ConfigureAwait(true);

                var snapshot = await _dashboard.BuildAsync(profile, cancellationToken).ConfigureAwait(true);

                ProgressPercent = snapshot.Progress.MandatoryPercent;
                ProgressFraction = snapshot.Progress.MandatoryFraction;

                ProgressText = Localization.Format(
                    LocalizationKeys.Home_TasksDone,
                    snapshot.Progress.MandatoryCompleted,
                    snapshot.Progress.MandatoryTotal);

                CurrentPhaseText = Localization.GetEnumName(snapshot.CurrentPhase);

                NextSteps.Clear();

                foreach (var step in snapshot.NextSteps)
                {
                    NextSteps.Add(new NextStepDisplay(
                        Localization.Get(step.TitleKey),
                        Localization.Get(step.DescriptionKey),
                        Localization.GetEnumName(step.Level),
                        step.ChecklistItemId));
                }

                Warnings.Clear();

                foreach (var warning in snapshot.Warnings)
                {
                    Warnings.Add(warning.Message);
                }

                Upcoming.Clear();

                foreach (var deadline in snapshot.Upcoming)
                {
                    var detail = deadline.DaysRemaining switch
                    {
                        0 => Localization.Get(LocalizationKeys.Deadline_DueTodayLabel),
                        < 0 => Localization.Format(
                            LocalizationKeys.Deadline_DaysOverdue,
                            Math.Abs(deadline.DaysRemaining)),
                        _ => Localization.Format(
                            LocalizationKeys.Deadline_DaysRemaining,
                            deadline.DaysRemaining)
                    };

                    Upcoming.Add(new UpcomingDisplay(deadline.Deadline.Title, detail));
                }

                foreach (var appointment in snapshot.UpcomingAppointments)
                {
                    var when = JapanTime
                        .ToJapan(appointment.ScheduledAt)
                        .ToString("yyyy-MM-dd HH:mm", Localization.CurrentCulture);

                    Upcoming.Add(new UpcomingDisplay(appointment.Title, when));
                }

                OnPropertyChanged(nameof(HasWarnings));
                OnPropertyChanged(nameof(HasNextSteps));
                OnPropertyChanged(nameof(HasUpcoming));

                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private Task StartOnboardingAsync() => _navigation.GoToOnboardingAsync();

    [RelayCommand]
    private Task OpenChecklistAsync() => _navigation.GoToChecklistAsync();

    [RelayCommand]
    private Task OpenDocumentsAsync() => _navigation.GoToDocumentsAsync();

    [RelayCommand]
    private Task OpenDeadlinesAsync() => _navigation.GoToDeadlinesAsync();

    private void Reset()
    {
        ProgressPercent = 0;
        ProgressFraction = 0d;
        ProgressText = string.Empty;
        CurrentPhaseText = string.Empty;

        NextSteps.Clear();
        Warnings.Clear();
        Upcoming.Clear();

        OnPropertyChanged(nameof(HasWarnings));
        OnPropertyChanged(nameof(HasNextSteps));
        OnPropertyChanged(nameof(HasUpcoming));
    }
}

/// <summary>A recommended action, already localized for display.</summary>
public sealed record NextStepDisplay(string Title, string Description, string LevelText, int? ChecklistItemId);

/// <summary>A deadline or appointment, already localized for display.</summary>
public sealed record UpcomingDisplay(string Title, string Detail);
