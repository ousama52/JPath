using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JPN_Path.Services;
using JPN_Path.ViewModels.Items;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

public sealed partial class DocumentsViewModel : BaseViewModel
{
    private readonly IUserProfileService _profiles;
    private readonly IRequirementService _requirements;
    private readonly IDocumentService _documents;
    private readonly IAppNavigation _navigation;

    private List<RequirementItemViewModel> _all = [];

    public DocumentsViewModel(
        IUserProfileService profiles,
        IRequirementService requirements,
        IDocumentService documents,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<DocumentsViewModel> logger)
        : base(localization, logger)
    {
        _profiles = profiles;
        _requirements = requirements;
        _documents = documents;
        _navigation = navigation;

        SearchText = string.Empty;
    }

    public ObservableCollection<RequirementItemViewModel> Items { get; } = [];

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial bool ShowOnlyMandatory { get; set; }

    [ObservableProperty]
    public partial bool ShowNeedingAttention { get; set; }

    /// <summary>
    /// True only once loading has settled, so the message does not appear while the
    /// requirements are still being evaluated.
    /// </summary>
    public bool IsEmpty => IsLoaded && !IsBusy && Items.Count == 0;

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(cancellationToken);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var profile = await _profiles.GetAsync(cancellationToken).ConfigureAwait(true);

                if (profile is null)
                {
                    _all = [];
                    Rebuild();
                    IsLoaded = true;
                    return;
                }

                await _documents.RefreshExpiredAsync(cancellationToken).ConfigureAwait(true);

                var requirements = await _requirements
                    .GetRequirementsAsync(profile, cancellationToken)
                    .ConfigureAwait(true);

                _all = requirements
                    .Where(r => r.AppliesToUser)
                    .Select(r => new RequirementItemViewModel(
                        r,
                        _documents.CheckHealth(r.Definition, r.UserDocument),
                        Localization))
                    .ToList();

                Rebuild();
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task OpenDetailAsync(RequirementItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        await _navigation.GoToDocumentDetailAsync(item.DocumentDefinitionId).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task OpenSourceAsync(RequirementItemViewModel? item)
    {
        if (item is null || !item.HasSource)
        {
            return;
        }

        var opened = await _navigation.OpenUrlAsync(item.SourceUrl).ConfigureAwait(true);

        if (!opened)
        {
            ErrorMessage = Text(LocalizationKeys.Error_OpenSourceFailed);
        }
    }

    private void Rebuild()
    {
        var query = _all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim();

            // All three names are searched so the official Japanese term works too.
            query = query.Where(i =>
                Contains(i.JapaneseName, term) ||
                Contains(i.EnglishName, term) ||
                Contains(i.BurmeseName, term));
        }

        if (ShowOnlyMandatory)
        {
            query = query.Where(i =>
                i.Level is RequirementLevel.Required or RequirementLevel.Conditional);
        }

        if (ShowNeedingAttention)
        {
            query = query.Where(i => i.NeedsAttention);
        }

        Items.Clear();

        foreach (var item in query)
        {
            Items.Add(item);
        }

        OnPropertyChanged(nameof(IsEmpty));
    }

    protected override void OnLoadStateChanged() => OnPropertyChanged(nameof(IsEmpty));

    private static bool Contains(string haystack, string needle) =>
        !string.IsNullOrEmpty(haystack)
        && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);

    partial void OnSearchTextChanged(string value) => Rebuild();

    partial void OnShowOnlyMandatoryChanged(bool value) => Rebuild();

    partial void OnShowNeedingAttentionChanged(bool value) => Rebuild();
}
