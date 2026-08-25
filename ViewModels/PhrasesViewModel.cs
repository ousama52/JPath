using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

public sealed partial class PhrasesViewModel : BaseViewModel
{
    private readonly IPhraseService _phrases;

    public PhrasesViewModel(
        IPhraseService phrases,
        ILocalizationService localization,
        ILogger<PhrasesViewModel> logger)
        : base(localization, logger)
    {
        _phrases = phrases;

        SearchText = string.Empty;
    }

    public ObservableCollection<PhraseEntry> Items { get; } = [];

    /// <summary>Null means every category.</summary>
    public IReadOnlyList<PhraseCategory?> Categories { get; } =
        new List<PhraseCategory?> { null }
            .Concat(Enum.GetValues<PhraseCategory>().Select(c => (PhraseCategory?)c))
            .ToList();

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial PhraseCategory? SelectedCategory { get; set; }

    /// <summary>True only once loading has settled.</summary>
    public bool IsEmpty => IsLoaded && !IsBusy && Items.Count == 0;

    protected override void OnLoadStateChanged() => OnPropertyChanged(nameof(IsEmpty));

    public string DescribeCategory(PhraseCategory? category) => category is { } value
        ? Localization.GetEnumName(value)
        : Text(LocalizationKeys.Common_All);

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        SearchAsync(cancellationToken);

    [RelayCommand]
    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var results = await _phrases
                    .SearchAsync(SearchText, SelectedCategory, cancellationToken)
                    .ConfigureAwait(true);

                Items.Clear();

                foreach (var phrase in results)
                {
                    Items.Add(phrase);
                }

                OnPropertyChanged(nameof(IsEmpty));
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private void SelectCategory(PhraseCategory? category) => SelectedCategory = category;

    partial void OnSearchTextChanged(string value) => SearchCommand.Execute(null);

    partial void OnSelectedCategoryChanged(PhraseCategory? value) => SearchCommand.Execute(null);
}
