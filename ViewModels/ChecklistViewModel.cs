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

/// <summary>How much of the checklist is shown.</summary>
public enum ChecklistFilter
{
    All = 0,
    Outstanding = 1,
    MandatoryOnly = 2
}

/// <summary>
/// A stage heading with the tasks under it.
///
/// This is a plain object holding its items rather than a collection subclass,
/// because the view renders the stages with a nested layout instead of the grouped
/// CollectionView. The Windows CollectionView is unreliable when a grouped source
/// is empty or cleared, which is exactly what happens while the checklist loads.
/// </summary>
public sealed class ChecklistStageGroup
{
    public ChecklistStageGroup(string title, string subtitle, IReadOnlyList<ChecklistItemViewModel> items)
    {
        Title = title;
        Subtitle = subtitle;
        Items = items;
    }

    public string Title { get; }

    public string Subtitle { get; }

    public IReadOnlyList<ChecklistItemViewModel> Items { get; }
}

public sealed partial class ChecklistViewModel : BaseViewModel
{
    private readonly IUserProfileService _profiles;
    private readonly IChecklistService _checklist;
    private readonly IAppNavigation _navigation;

    private IReadOnlyList<ChecklistGroup> _groups = [];
    private UserProfile? _profile;

    public ChecklistViewModel(
        IUserProfileService profiles,
        IChecklistService checklist,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<ChecklistViewModel> logger)
        : base(localization, logger)
    {
        _profiles = profiles;
        _checklist = checklist;
        _navigation = navigation;
    }

    public ObservableCollection<ChecklistStageGroup> Groups { get; } = [];

    [ObservableProperty]
    public partial ChecklistFilter Filter { get; set; }

    /// <summary>False until onboarding has produced a profile to generate from.</summary>
    [ObservableProperty]
    public partial bool HasProfile { get; set; }

    public bool IsEmpty => Groups.Count == 0;

    /// <summary>True once the first load has finished and is not being repeated.</summary>
    private bool Settled => IsLoaded && !IsBusy;

    /// <summary>
    /// True when there is nothing to show because onboarding has not run. The page
    /// then offers to start it, instead of a Regenerate button that would do nothing.
    /// </summary>
    public bool NeedsOnboarding => Settled && !HasProfile;

    /// <summary>
    /// True when a profile exists but the current filter hides everything. Both
    /// empty states wait for the load to settle, so neither flashes up while the
    /// tasks are still being read.
    /// </summary>
    public bool IsFilteredEmpty => Settled && HasProfile && IsEmpty;

    public IReadOnlyList<ChecklistFilter> Filters { get; } = Enum.GetValues<ChecklistFilter>();

    public string FilterAllText => Text(LocalizationKeys.Checklist_FilterAll);

    public string FilterOutstandingText => Text(LocalizationKeys.Checklist_FilterOutstanding);

    public string FilterMandatoryText => Text(LocalizationKeys.Checklist_FilterMandatory);

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(cancellationToken);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                _profile = await _profiles.GetAsync(cancellationToken).ConfigureAwait(true);

                HasProfile = _profile is { OnboardingCompleted: true };

                if (_profile is null)
                {
                    _groups = [];
                    Rebuild();
                    IsLoaded = true;
                    return;
                }

                _groups = await _checklist
                    .GetGroupedAsync(_profile, cancellationToken)
                    .ConfigureAwait(true);

                Rebuild();
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task RegenerateAsync(CancellationToken cancellationToken)
    {
        if (_profile is null)
        {
            return;
        }

        var succeeded = await RunGuardedAsync(
            async () =>
            {
                await _checklist.GenerateAsync(_profile, cancellationToken).ConfigureAwait(true);

                _groups = await _checklist
                    .GetGroupedAsync(_profile, cancellationToken)
                    .ConfigureAwait(true);

                Rebuild();
            },
            LocalizationKeys.Error_GenerateChecklist,
            cancellationToken).ConfigureAwait(true);

        if (succeeded)
        {
            StatusMessage = Text(LocalizationKeys.Checklist_Regenerated);
        }
    }

    [RelayCommand]
    private async Task ToggleAsync(ChecklistItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var target = !item.Item.IsCompleted;

        var succeeded = await RunGuardedAsync(
            async () =>
            {
                await _checklist.SetCompletedAsync(item.Id, target).ConfigureAwait(true);

                item.Item.IsCompleted = target;
                item.IsCompleted = target;
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);

        if (!succeeded)
        {
            // Put the checkbox back where it was so the UI matches the database.
            item.IsCompleted = item.Item.IsCompleted;
            return;
        }

        if (Filter != ChecklistFilter.All)
        {
            Rebuild();
        }
    }

    [RelayCommand]
    private async Task OpenDocumentAsync(ChecklistItemViewModel? item)
    {
        if (item?.DocumentDefinitionId is not { } documentDefinitionId)
        {
            return;
        }

        await _navigation.GoToDocumentDetailAsync(documentDefinitionId).ConfigureAwait(true);
    }

    [RelayCommand]
    private void SetFilter(ChecklistFilter filter) => Filter = filter;

    [RelayCommand]
    private Task StartOnboardingAsync() => _navigation.GoToOnboardingAsync();

    private void Rebuild()
    {
        Groups.Clear();

        foreach (var group in _groups)
        {
            var visible = group.Items.Where(Matches).ToList();

            if (visible.Count == 0)
            {
                continue;
            }

            var subtitle = Localization.Format(
                LocalizationKeys.Checklist_ItemsInStage,
                visible.Count);

            Groups.Add(new ChecklistStageGroup(
                Text(group.Stage.TitleKey),
                subtitle,
                visible.Select(i => new ChecklistItemViewModel(i, Localization)).ToList()));
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnLoadStateChanged();
    }

    private bool Matches(ChecklistItem item) => Filter switch
    {
        ChecklistFilter.Outstanding =>
            !item.IsCompleted && item.RequirementLevel != RequirementLevel.NotApplicable,

        ChecklistFilter.MandatoryOnly =>
            item.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional,

        _ => true
    };

    partial void OnFilterChanged(ChecklistFilter value) => Rebuild();

    partial void OnHasProfileChanged(bool value) => OnLoadStateChanged();

    protected override void OnLoadStateChanged()
    {
        OnPropertyChanged(nameof(NeedsOnboarding));
        OnPropertyChanged(nameof(IsFilteredEmpty));
    }
}
