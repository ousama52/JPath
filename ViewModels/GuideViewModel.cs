using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>A guide article shaped for the list. Titles stay in all three languages.</summary>
public sealed class GuideListItem
{
    public GuideListItem(GuideArticleView view, string categoryText, string localizedTitle, string secondaryTitle)
    {
        View = view;
        CategoryText = categoryText;
        LocalizedTitle = localizedTitle;
        SecondaryTitle = secondaryTitle;
    }

    public GuideArticleView View { get; }

    public int Id => View.Article.Id;

    public string LocalizedTitle { get; }

    public string SecondaryTitle { get; }

    public string CategoryText { get; }

    public bool SourceNeedsVerification => View.SourceNeedsVerification;
}

public sealed partial class GuideViewModel : BaseViewModel
{
    private readonly IGuideService _guide;
    private readonly IAppNavigation _navigation;

    public GuideViewModel(
        IGuideService guide,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<GuideViewModel> logger)
        : base(localization, logger)
    {
        _guide = guide;
        _navigation = navigation;

        SearchText = string.Empty;
    }

    public ObservableCollection<GuideListItem> Items { get; } = [];

    /// <summary>Null means every category.</summary>
    public IReadOnlyList<GuideCategory?> Categories { get; } =
        new List<GuideCategory?> { null }
            .Concat(Enum.GetValues<GuideCategory>().Select(c => (GuideCategory?)c))
            .ToList();

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial GuideCategory? SelectedCategory { get; set; }

    /// <summary>True only once loading has settled.</summary>
    public bool IsEmpty => IsLoaded && !IsBusy && Items.Count == 0;

    protected override void OnLoadStateChanged() => OnPropertyChanged(nameof(IsEmpty));

    public string DescribeCategory(GuideCategory? category) => category is { } value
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
                var results = await _guide
                    .SearchAsync(SearchText, SelectedCategory, cancellationToken)
                    .ConfigureAwait(true);

                Items.Clear();

                foreach (var view in results)
                {
                    var article = view.Article;

                    var localized = Localization.CurrentLanguage switch
                    {
                        AppLanguage.Japanese => article.JapaneseTitle,
                        AppLanguage.Burmese => string.IsNullOrWhiteSpace(article.BurmeseTitle)
                            ? article.EnglishTitle
                            : article.BurmeseTitle,
                        _ => article.EnglishTitle
                    };

                    var secondary = Localization.CurrentLanguage == AppLanguage.Japanese
                        ? article.EnglishTitle
                        : article.JapaneseTitle;

                    Items.Add(new GuideListItem(
                        view,
                        Localization.GetEnumName(article.Category),
                        localized,
                        secondary));
                }

                OnPropertyChanged(nameof(IsEmpty));
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task OpenAsync(GuideListItem? item)
    {
        if (item is null)
        {
            return;
        }

        await _navigation.GoToGuideDetailAsync(item.Id).ConfigureAwait(true);
    }

    [RelayCommand]
    private void SelectCategory(GuideCategory? category) => SelectedCategory = category;

    partial void OnSearchTextChanged(string value) => SearchCommand.Execute(null);

    partial void OnSelectedCategoryChanged(GuideCategory? value) => SearchCommand.Execute(null);
}
