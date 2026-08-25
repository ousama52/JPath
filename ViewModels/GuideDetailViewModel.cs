using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

public sealed partial class GuideDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IGuideService _guide;
    private readonly IAppNavigation _navigation;

    public GuideDetailViewModel(
        IGuideService guide,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<GuideDetailViewModel> logger)
        : base(localization, logger)
    {
        _guide = guide;
        _navigation = navigation;

        JapaneseTitle = string.Empty;
        LocalizedTitle = string.Empty;
        Body = string.Empty;
        AppliesTo = string.Empty;
        CategoryText = string.Empty;
        SourceOrganization = string.Empty;
        SourceTitle = string.Empty;
        SourceUrl = string.Empty;
        LastVerifiedText = string.Empty;
    }

    [ObservableProperty]
    public partial int ArticleId { get; set; }

    [ObservableProperty]
    public partial string JapaneseTitle { get; set; }

    [ObservableProperty]
    public partial string LocalizedTitle { get; set; }

    [ObservableProperty]
    public partial string Body { get; set; }

    [ObservableProperty]
    public partial string AppliesTo { get; set; }

    [ObservableProperty]
    public partial string CategoryText { get; set; }

    [ObservableProperty]
    public partial string SourceOrganization { get; set; }

    [ObservableProperty]
    public partial string SourceTitle { get; set; }

    [ObservableProperty]
    public partial string SourceUrl { get; set; }

    [ObservableProperty]
    public partial string LastVerifiedText { get; set; }

    [ObservableProperty]
    public partial bool SourceNeedsVerification { get; set; }

    public bool HasSource => !string.IsNullOrWhiteSpace(SourceUrl);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.TryGetValue("articleId", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            ArticleId = id;
            IsLoaded = false;
        }
    }

    public override async Task OnAppearingAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoaded || ArticleId == 0)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                var view = await _guide.GetAsync(ArticleId, cancellationToken).ConfigureAwait(true);

                if (view is null)
                {
                    ErrorMessage = Text(LocalizationKeys.Error_LoadData);
                    return;
                }

                var article = view.Article;

                JapaneseTitle = article.JapaneseTitle;

                LocalizedTitle = Localization.CurrentLanguage switch
                {
                    AppLanguage.Japanese => article.EnglishTitle,
                    AppLanguage.Burmese => string.IsNullOrWhiteSpace(article.BurmeseTitle)
                        ? article.EnglishTitle
                        : article.BurmeseTitle,
                    _ => article.EnglishTitle
                };

                Body = Text(article.BodyKey);
                AppliesTo = Text(article.AppliesToKey);
                CategoryText = Localization.GetEnumName(article.Category);

                SourceOrganization = view.Source?.Organization ?? string.Empty;
                SourceTitle = view.Source?.Title ?? string.Empty;
                SourceUrl = view.Source?.Url ?? string.Empty;
                SourceNeedsVerification = view.SourceNeedsVerification;

                LastVerifiedText = view.Source?.LastVerifiedAt is { } verified
                    ? verified.ToString("yyyy-MM-dd", Localization.CurrentCulture)
                    : Text(LocalizationKeys.Source_NotVerified);

                OnPropertyChanged(nameof(HasSource));
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task OpenSourceAsync()
    {
        if (!HasSource)
        {
            return;
        }

        var opened = await _navigation.OpenUrlAsync(SourceUrl).ConfigureAwait(true);

        if (!opened)
        {
            ErrorMessage = Text(LocalizationKeys.Error_OpenSourceFailed);
        }
    }

    [RelayCommand]
    private Task GoBackAsync() => _navigation.GoBackAsync();
}
