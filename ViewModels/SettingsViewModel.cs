using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>
/// Language, reminders and the data controls. Export writes a file the user chooses
/// where to keep; nothing is uploaded, and deletion is confirmed before it happens.
/// </summary>
public sealed partial class SettingsViewModel : BaseViewModel
{
    private readonly IBackupService _backup;
    private readonly INotificationService _notifications;
    private readonly ISettingsRepository _settings;
    private readonly IUserProfileService _profiles;
    private readonly IFileExporter _fileExporter;
    private readonly IAppNavigation _navigation;

    public SettingsViewModel(
        IBackupService backup,
        INotificationService notifications,
        ISettingsRepository settings,
        IUserProfileService profiles,
        IFileExporter fileExporter,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<SettingsViewModel> logger)
        : base(localization, logger)
    {
        _backup = backup;
        _notifications = notifications;
        _settings = settings;
        _profiles = profiles;
        _fileExporter = fileExporter;
        _navigation = navigation;
    }

    public IReadOnlyList<AppLanguage> Languages { get; } = Enum.GetValues<AppLanguage>();

    [ObservableProperty]
    public partial AppLanguage SelectedLanguage { get; set; }

    [ObservableProperty]
    public partial bool NotificationsEnabled { get; set; }

    public string PrivacySummary => Text(LocalizationKeys.Privacy_Summary);

    public string DisclaimerText => Text(LocalizationKeys.Disclaimer_Full);

    public string ExportWarning => Text(LocalizationKeys.Settings_BackupSensitiveWarning);

    public string DescribeLanguage(AppLanguage language) => Localization.GetEnumName(language);

    public override async Task OnAppearingAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoaded)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                SelectedLanguage = Localization.CurrentLanguage;

                var stored = await _settings
                    .GetAsync(NotificationService.EnabledSettingKey, cancellationToken)
                    .ConfigureAwait(true);

                NotificationsEnabled = !bool.TryParse(stored, out var enabled) || enabled;

                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ChangeLanguageAsync(AppLanguage language)
    {
        await RunGuardedAsync(
            async () =>
            {
                await Localization.SetLanguageAsync(language).ConfigureAwait(true);

                SelectedLanguage = language;

                var profile = await _profiles.GetAsync().ConfigureAwait(true);

                if (profile is not null)
                {
                    profile.PreferredLanguage = language;
                    await _profiles.SaveAsync(profile).ConfigureAwait(true);
                }

                // Reminder text is localized, so the schedule is rebuilt in the new language.
                await _notifications.RescheduleAllAsync().ConfigureAwait(true);

                OnPropertyChanged(string.Empty);

                // Nothing is half-entered on this screen, so the shell can be
                // rebuilt to bring the tab titles across too.
                await _navigation.RestartShellAsync().ConfigureAwait(true);
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);
    }

    /// <summary>
    /// The switch writes straight through. The IsLoaded guard stops the initial read
    /// of the stored value from looking like a change the user made.
    /// </summary>
    partial void OnNotificationsEnabledChanged(bool value)
    {
        if (!IsLoaded)
        {
            return;
        }

        _ = ApplyNotificationPreferenceAsync(value);
    }

    private async Task ApplyNotificationPreferenceAsync(bool enabled)
    {
        await RunGuardedAsync(
            async () =>
            {
                await _settings
                    .SetAsync(NotificationService.EnabledSettingKey, enabled.ToString())
                    .ConfigureAwait(true);

                await _notifications.RescheduleAllAsync().ConfigureAwait(true);
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ExportAsync(CancellationToken cancellationToken)
    {
        var succeeded = await RunGuardedAsync(
            async () =>
            {
                var json = await _backup.ExportToJsonAsync(cancellationToken).ConfigureAwait(true);

                var path = await _fileExporter
                    .SaveTextAsync("jpnpath-backup.json", json, cancellationToken)
                    .ConfigureAwait(true);

                if (string.IsNullOrEmpty(path))
                {
                    ErrorMessage = Text(LocalizationKeys.Error_ExportFailed);
                    return;
                }

                StatusMessage = Localization.Format(LocalizationKeys.Settings_ExportSucceeded, path);
            },
            LocalizationKeys.Error_ExportFailed,
            cancellationToken).ConfigureAwait(true);

        if (!succeeded)
        {
            Logger.LogWarning("An export did not complete.");
        }
    }

    [RelayCommand]
    private async Task ImportAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var json = await _fileExporter.ReadTextAsync(cancellationToken).ConfigureAwait(true);

                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                var result = await _backup.ImportFromJsonAsync(json, cancellationToken).ConfigureAwait(true);

                if (!result.Succeeded)
                {
                    ErrorMessage = Text(result.ErrorKey);
                    return;
                }

                await _notifications.RescheduleAllAsync(cancellationToken).ConfigureAwait(true);

                StatusMessage = Text(LocalizationKeys.Settings_ImportSucceeded);
            },
            LocalizationKeys.Error_ImportFailed,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task DeleteAllDataAsync(CancellationToken cancellationToken)
    {
        var confirmed = await _navigation.ConfirmAsync(
            Text(LocalizationKeys.Settings_DeleteAllData),
            Text(LocalizationKeys.Settings_DeleteConfirm),
            Text(LocalizationKeys.Action_Delete),
            Text(LocalizationKeys.Action_Cancel)).ConfigureAwait(true);

        if (!confirmed)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                await _notifications.CancelAllAsync(cancellationToken).ConfigureAwait(true);
                await _backup.DeleteAllUserDataAsync(cancellationToken).ConfigureAwait(true);

                StatusMessage = Text(LocalizationKeys.Settings_DataDeleted);
            },
            LocalizationKeys.Error_Generic,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private Task OpenProfileAsync() => _navigation.GoToOnboardingAsync();

    [RelayCommand]
    private Task OpenSourcesAsync() => _navigation.GoToGuideAsync();
}
