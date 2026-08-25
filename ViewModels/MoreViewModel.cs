using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>
/// A hub for the screens that do not warrant a tab of their own. Keeping the tab
/// bar to six entries leaves the labels readable in all three languages.
/// </summary>
public sealed partial class MoreViewModel : BaseViewModel
{
    private readonly IAppNavigation _navigation;

    public MoreViewModel(
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<MoreViewModel> logger)
        : base(localization, logger)
    {
        _navigation = navigation;
    }

    [RelayCommand]
    private Task OpenPhrasesAsync() => _navigation.GoToRouteAsync(Routes.Phrases);

    [RelayCommand]
    private Task OpenEmergencyAsync() => _navigation.GoToRouteAsync(Routes.Emergency);

    [RelayCommand]
    private Task OpenContactsAsync() => _navigation.GoToRouteAsync(Routes.Contacts);

    [RelayCommand]
    private Task OpenSourcesAsync() => _navigation.GoToRouteAsync(Routes.Sources);

    [RelayCommand]
    private Task OpenSettingsAsync() => _navigation.GoToRouteAsync(Routes.Settings);
}
