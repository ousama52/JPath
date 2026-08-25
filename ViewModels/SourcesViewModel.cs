using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>A source shaped for display, including its verification state.</summary>
public sealed class SourceDisplay
{
    public SourceDisplay(InformationSource source, string lastVerifiedText)
    {
        Source = source;
        LastVerifiedText = lastVerifiedText;
    }

    public InformationSource Source { get; }

    public string Organization => Source.Organization;

    public string Title => Source.Title;

    public string Url => Source.Url;

    public string LastVerifiedText { get; }

    public bool NeedsVerification => !Source.IsVerified;

    public string AccessibilityDescription => $"{Organization}. {Title}. {LastVerifiedText}";
}

/// <summary>
/// Lists every organization behind the content, so a user can check any claim the
/// app makes against the publisher rather than taking it on trust.
/// </summary>
public sealed partial class SourcesViewModel : BaseViewModel
{
    private readonly ISourceService _sources;
    private readonly IAppNavigation _navigation;

    public SourcesViewModel(
        ISourceService sources,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<SourcesViewModel> logger)
        : base(localization, logger)
    {
        _sources = sources;
        _navigation = navigation;
    }

    public ObservableCollection<SourceDisplay> Items { get; } = [];

    public string IntroText => Text(LocalizationKeys.Sources_Intro);

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(cancellationToken);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var sources = await _sources.GetAllAsync(cancellationToken).ConfigureAwait(true);

                Items.Clear();

                foreach (var source in sources)
                {
                    var verified = source.LastVerifiedAt is { } at
                        ? at.ToString("yyyy-MM-dd", Localization.CurrentCulture)
                        : Text(LocalizationKeys.Source_NotVerified);

                    Items.Add(new SourceDisplay(source, verified));
                }

                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task OpenAsync(SourceDisplay? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Url))
        {
            return;
        }

        var opened = await _navigation.OpenUrlAsync(item.Url).ConfigureAwait(true);

        if (!opened)
        {
            ErrorMessage = Text(LocalizationKeys.Error_OpenSourceFailed);
        }
    }
}
