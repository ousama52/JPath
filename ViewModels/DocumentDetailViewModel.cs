using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>
/// Editing what the user actually holds for one requirement. The requirement text
/// itself is read only here: it belongs to the reference data.
/// </summary>
public sealed partial class DocumentDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IUserProfileService _profiles;
    private readonly IRequirementService _requirements;
    private readonly IDocumentService _documents;
    private readonly IAppNavigation _navigation;

    private ResolvedRequirement? _requirement;
    private UserDocument? _userDocument;

    public DocumentDetailViewModel(
        IUserProfileService profiles,
        IRequirementService requirements,
        IDocumentService documents,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<DocumentDetailViewModel> logger)
        : base(localization, logger)
    {
        _profiles = profiles;
        _requirements = requirements;
        _documents = documents;
        _navigation = navigation;

        JapaneseName = string.Empty;
        LocalizedName = string.Empty;
        Description = string.Empty;
        Reason = string.Empty;
        LevelText = string.Empty;
        LevelGlyph = string.Empty;
        ProvidedByText = string.Empty;
        SourceOrganization = string.Empty;
        SourceUrl = string.Empty;
        FreshnessText = string.Empty;
        Notes = string.Empty;
        MaximumAgeText = string.Empty;

        Statuses = EnumOptions.Create<DocumentStatus>(localization);
        SelectedStatus = EnumOptions.Find(Statuses, DocumentStatus.NotStarted);
    }

    [ObservableProperty]
    public partial int DocumentDefinitionId { get; set; }

    [ObservableProperty]
    public partial string JapaneseName { get; set; }

    [ObservableProperty]
    public partial string LocalizedName { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    [ObservableProperty]
    public partial string Reason { get; set; }

    [ObservableProperty]
    public partial string LevelText { get; set; }

    [ObservableProperty]
    public partial string LevelGlyph { get; set; }

    [ObservableProperty]
    public partial string ProvidedByText { get; set; }

    [ObservableProperty]
    public partial string SourceOrganization { get; set; }

    [ObservableProperty]
    public partial string SourceUrl { get; set; }

    [ObservableProperty]
    public partial bool SourceNeedsVerification { get; set; }

    [ObservableProperty]
    public partial string FreshnessText { get; set; }

    [ObservableProperty]
    public partial string MaximumAgeText { get; set; }

    [ObservableProperty]
    public partial EnumOption<DocumentStatus>? SelectedStatus { get; set; }

    [ObservableProperty]
    public partial bool HasIssueDate { get; set; }

    [ObservableProperty]
    public partial DateTime IssueDate { get; set; }

    [ObservableProperty]
    public partial bool HasExpiryDate { get; set; }

    [ObservableProperty]
    public partial DateTime ExpiryDate { get; set; }

    [ObservableProperty]
    public partial bool OriginalAvailable { get; set; }

    [ObservableProperty]
    public partial bool CopyAvailable { get; set; }

    [ObservableProperty]
    public partial bool TranslationAvailable { get; set; }

    [ObservableProperty]
    public partial bool TranslationChecked { get; set; }

    [ObservableProperty]
    public partial string Notes { get; set; }

    [ObservableProperty]
    public partial bool OriginalRequired { get; set; }

    [ObservableProperty]
    public partial bool CopyRequired { get; set; }

    [ObservableProperty]
    public partial bool TranslationRequired { get; set; }

    [ObservableProperty]
    public partial bool ExpiryApplicable { get; set; }

    public ObservableCollection<EnumOption<DocumentStatus>> Statuses { get; }

    public bool HasSource => !string.IsNullOrWhiteSpace(SourceUrl);

    public bool HasFreshnessText => !string.IsNullOrEmpty(FreshnessText);

    public bool HasMaximumAge => !string.IsNullOrEmpty(MaximumAgeText);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.TryGetValue("documentDefinitionId", out var raw)
            && int.TryParse(Convert.ToString(raw), out var id))
        {
            DocumentDefinitionId = id;
            IsLoaded = false;
        }
    }

    public override async Task OnAppearingAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoaded || DocumentDefinitionId == 0)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                var profile = await _profiles.GetAsync(cancellationToken).ConfigureAwait(true);

                if (profile is null)
                {
                    return;
                }

                _requirement = await _requirements
                    .GetRequirementAsync(profile, DocumentDefinitionId, cancellationToken)
                    .ConfigureAwait(true);

                if (_requirement is null)
                {
                    ErrorMessage = Text(LocalizationKeys.Error_LoadData);
                    return;
                }

                _userDocument = await _documents
                    .GetOrCreateAsync(DocumentDefinitionId, cancellationToken)
                    .ConfigureAwait(true);

                ApplyToForm(_requirement, _userDocument);

                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (_userDocument is null)
        {
            return;
        }

        var succeeded = await RunGuardedAsync(
            async () =>
            {
                ApplyFormTo(_userDocument);

                var validation = await _documents
                    .SaveAsync(_userDocument, cancellationToken)
                    .ConfigureAwait(true);

                if (!validation.IsValid)
                {
                    ShowValidationErrors(validation);
                    return;
                }

                if (_requirement is not null)
                {
                    var health = _documents.CheckHealth(_requirement.Definition, _userDocument);
                    FreshnessText = DescribeFreshness(health);
                    OnPropertyChanged(nameof(HasFreshnessText));
                }
            },
            LocalizationKeys.Error_SaveDocument,
            cancellationToken).ConfigureAwait(true);

        if (succeeded && !HasError)
        {
            StatusMessage = Text(LocalizationKeys.Action_Save);
        }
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

    private void ApplyToForm(ResolvedRequirement requirement, UserDocument document)
    {
        var definition = requirement.Definition;

        JapaneseName = definition.JapaneseName;

        LocalizedName = Localization.CurrentLanguage switch
        {
            AppLanguage.Japanese => definition.EnglishName,
            AppLanguage.Burmese => string.IsNullOrWhiteSpace(definition.BurmeseName)
                ? definition.EnglishName
                : definition.BurmeseName,
            _ => definition.EnglishName
        };

        Description = Text(definition.DescriptionKey);
        Reason = Text(requirement.Evaluation.ReasonKey);
        LevelText = Localization.GetEnumName(requirement.Level);

        LevelGlyph = requirement.Level switch
        {
            RequirementLevel.Required => "❗",
            RequirementLevel.Conditional => "❓",
            RequirementLevel.ConfirmWithAuthority => "ℹ",
            RequirementLevel.Recommended => "☆",
            RequirementLevel.Optional => "○",
            _ => "–"
        };

        ProvidedByText = Localization.GetEnumName(definition.ProvidedBy);
        SourceOrganization = requirement.Source?.Organization ?? string.Empty;
        SourceUrl = requirement.Source?.Url ?? string.Empty;
        SourceNeedsVerification = requirement.SourceNeedsVerification;

        OriginalRequired = definition.OriginalRequired;
        CopyRequired = definition.CopyRequired;
        TranslationRequired = definition.TranslationRequired;
        ExpiryApplicable = definition.ExpiryApplicable;

        MaximumAgeText = definition.MaximumAgeDays is { } days
            ? Localization.Format(LocalizationKeys.Document_MaximumAge, days)
            : string.Empty;

        SelectedStatus = EnumOptions.Find(Statuses, document.Status);

        HasIssueDate = document.IssueDate.HasValue;
        IssueDate = document.IssueDate.HasValue
            ? JapanTime.ToJapan(document.IssueDate.Value).DateTime
            : DateTime.Today;

        HasExpiryDate = document.ExpiryDate.HasValue;
        ExpiryDate = document.ExpiryDate.HasValue
            ? JapanTime.ToJapan(document.ExpiryDate.Value).DateTime
            : DateTime.Today.AddYears(1);

        OriginalAvailable = document.OriginalAvailable;
        CopyAvailable = document.CopyAvailable;
        TranslationAvailable = document.TranslationAvailable;
        TranslationChecked = document.TranslationChecked;
        Notes = document.Notes;

        var health = _documents.CheckHealth(definition, document);
        FreshnessText = DescribeFreshness(health);

        OnPropertyChanged(nameof(HasSource));
        OnPropertyChanged(nameof(HasFreshnessText));
        OnPropertyChanged(nameof(HasMaximumAge));
    }

    private void ApplyFormTo(UserDocument document)
    {
        document.Status = SelectedStatus?.Value ?? DocumentStatus.NotStarted;
        document.IssueDate = HasIssueDate
            ? JapanTime.FromJapanDate(DateOnly.FromDateTime(IssueDate))
            : null;
        document.ExpiryDate = HasExpiryDate
            ? JapanTime.FromJapanDate(DateOnly.FromDateTime(ExpiryDate))
            : null;
        document.OriginalAvailable = OriginalAvailable;
        document.CopyAvailable = CopyAvailable;
        document.TranslationAvailable = TranslationAvailable;
        document.TranslationChecked = TranslationChecked;
        document.Notes = Notes?.Trim() ?? string.Empty;
    }

    private string DescribeFreshness(DocumentHealth health) => health.Freshness switch
    {
        FreshnessResult.Fresh => Text(LocalizationKeys.Document_Freshness_Ok),
        FreshnessResult.TooOld => Localization.Format(
            LocalizationKeys.Document_Freshness_TooOld,
            health.AgeInDays ?? 0,
            health.MaximumAgeDays ?? 0),
        FreshnessResult.IssueDateMissing => Text(LocalizationKeys.Document_Freshness_NoIssueDate),
        _ => string.Empty
    };
}
