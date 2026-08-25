using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>A deadline shaped for display, with its state already worked out.</summary>
public sealed class DeadlineDisplay
{
    public DeadlineDisplay(DeadlineView view, string statusText, string detailText, string glyph)
    {
        View = view;
        StatusText = statusText;
        DetailText = detailText;
        Glyph = glyph;
    }

    public DeadlineView View { get; }

    public int Id => View.Deadline.Id;

    public string Title => View.Deadline.Title;

    public string StatusText { get; }

    public string DetailText { get; }

    /// <summary>Paired with the status text so state is not colour only.</summary>
    public string Glyph { get; }

    public bool IsOverdue => View.Status == DeadlineStatus.Overdue;

    public bool IsSystemGenerated => View.Deadline.IsSystemGenerated;

    public string AccessibilityDescription => $"{Title}. {StatusText}. {DetailText}";
}

public sealed partial class DeadlinesViewModel : BaseViewModel
{
    private readonly IDeadlineService _deadlines;
    private readonly INotificationService _notifications;
    private readonly IUserProfileService _profiles;

    public DeadlinesViewModel(
        IDeadlineService deadlines,
        INotificationService notifications,
        IUserProfileService profiles,
        ILocalizationService localization,
        ILogger<DeadlinesViewModel> logger)
        : base(localization, logger)
    {
        _deadlines = deadlines;
        _notifications = notifications;
        _profiles = profiles;

        NewTitle = string.Empty;
        NewDueDate = DateTime.Today.AddDays(30);
        NewReminderDays = 7;
    }

    public ObservableCollection<DeadlineDisplay> Items { get; } = [];

    [ObservableProperty]
    public partial string NewTitle { get; set; }

    [ObservableProperty]
    public partial DateTime NewDueDate { get; set; }

    [ObservableProperty]
    public partial int NewReminderDays { get; set; }

    [ObservableProperty]
    public partial bool IsAdding { get; set; }

    /// <summary>True only once loading has settled.</summary>
    public bool IsEmpty => IsLoaded && !IsBusy && Items.Count == 0;

    protected override void OnLoadStateChanged() => OnPropertyChanged(nameof(IsEmpty));

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(cancellationToken);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var profile = await _profiles.GetAsync(cancellationToken).ConfigureAwait(true);

                if (profile is not null)
                {
                    // Document expiry dates the user has entered become deadlines here,
                    // so the calendar reflects the documents without a manual step.
                    await _deadlines
                        .SyncDocumentExpiryDeadlinesAsync(profile, cancellationToken)
                        .ConfigureAwait(true);
                }

                await ReloadListAsync(cancellationToken).ConfigureAwait(true);

                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private void StartAdding()
    {
        ClearMessages();
        NewTitle = string.Empty;
        NewDueDate = DateTime.Today.AddDays(30);
        NewReminderDays = 7;
        IsAdding = true;
    }

    [RelayCommand]
    private void CancelAdding()
    {
        IsAdding = false;
        ClearMessages();
    }

    [RelayCommand]
    private async Task AddAsync(CancellationToken cancellationToken)
    {
        var deadline = new Deadline
        {
            Title = NewTitle?.Trim() ?? string.Empty,
            DueDate = JapanTime.FromJapanDate(DateOnly.FromDateTime(NewDueDate)),
            ReminderDays = NewReminderDays
        };

        var succeeded = await RunGuardedAsync(
            async () =>
            {
                var validation = await _deadlines.SaveAsync(deadline, cancellationToken).ConfigureAwait(true);

                if (!validation.IsValid)
                {
                    ShowValidationErrors(validation);
                    return;
                }

                await _notifications.RescheduleAllAsync(cancellationToken).ConfigureAwait(true);
                await ReloadListAsync(cancellationToken).ConfigureAwait(true);

                IsAdding = false;
            },
            LocalizationKeys.Error_Generic,
            cancellationToken).ConfigureAwait(true);

        if (succeeded && !HasError)
        {
            StatusMessage = Text(LocalizationKeys.Action_Save);
        }
    }

    [RelayCommand]
    private async Task CompleteAsync(DeadlineDisplay? item)
    {
        if (item is null)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                await _deadlines.CompleteAsync(item.Id).ConfigureAwait(true);
                await _notifications.CancelAsync("deadline." + item.Id).ConfigureAwait(true);
                await ReloadListAsync(CancellationToken.None).ConfigureAwait(true);
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task DeleteAsync(DeadlineDisplay? item)
    {
        if (item is null)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                await _deadlines.DeleteAsync(item.Id).ConfigureAwait(true);
                await _notifications.CancelAsync("deadline." + item.Id).ConfigureAwait(true);
                await ReloadListAsync(CancellationToken.None).ConfigureAwait(true);
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);
    }

    private async Task ReloadListAsync(CancellationToken cancellationToken)
    {
        var views = await _deadlines.GetActiveAsync(cancellationToken).ConfigureAwait(true);

        Items.Clear();

        foreach (var view in views)
        {
            var detail = view.DaysRemaining switch
            {
                0 => Text(LocalizationKeys.Deadline_DueTodayLabel),
                < 0 => Localization.Format(
                    LocalizationKeys.Deadline_DaysOverdue,
                    Math.Abs(view.DaysRemaining)),
                _ => Localization.Format(LocalizationKeys.Deadline_DaysRemaining, view.DaysRemaining)
            };

            var glyph = view.Status switch
            {
                DeadlineStatus.Overdue => "⚠",
                DeadlineStatus.DueToday => "◉",
                DeadlineStatus.Completed => "✓",
                DeadlineStatus.Cancelled => "–",
                _ => "○"
            };

            Items.Add(new DeadlineDisplay(
                view,
                Localization.GetEnumName(view.Status),
                detail,
                glyph));
        }

        OnPropertyChanged(nameof(IsEmpty));
    }
}
