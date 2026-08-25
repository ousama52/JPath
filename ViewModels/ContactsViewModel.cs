using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;
using JPN_Path.Services;
using Microsoft.Extensions.Logging;
// Disambiguates from Microsoft.Maui.ApplicationModel.Communication.Contact.
using Contact = JpnPath.Core.Models.Contact;

namespace JPN_Path.ViewModels;

public sealed partial class ContactsViewModel : BaseViewModel
{
    private readonly IContactService _contacts;
    private readonly IAppNavigation _navigation;

    private Contact _editing = new();

    public ContactsViewModel(
        IContactService contacts,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<ContactsViewModel> logger)
        : base(localization, logger)
    {
        _contacts = contacts;
        _navigation = navigation;

        EditName = string.Empty;
        EditPhone = string.Empty;
        EditEmail = string.Empty;
        EditOrganization = string.Empty;

        ContactTypes = EnumOptions.Create<ContactType>(localization);
        EditType = EnumOptions.Find(ContactTypes, ContactType.Other);
    }

    public ObservableCollection<Contact> Items { get; } = [];

    public ObservableCollection<EnumOption<ContactType>> ContactTypes { get; }

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    public partial string EditName { get; set; }

    [ObservableProperty]
    public partial string EditPhone { get; set; }

    [ObservableProperty]
    public partial string EditEmail { get; set; }

    [ObservableProperty]
    public partial string EditOrganization { get; set; }

    [ObservableProperty]
    public partial EnumOption<ContactType>? EditType { get; set; }

    [ObservableProperty]
    public partial bool EditIsEmergency { get; set; }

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
                var contacts = await _contacts.GetAllAsync(cancellationToken).ConfigureAwait(true);

                Items.Clear();

                foreach (var contact in contacts)
                {
                    Items.Add(contact);
                }

                OnPropertyChanged(nameof(IsEmpty));
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private void StartAdding()
    {
        ClearMessages();

        _editing = new Contact();
        EditName = string.Empty;
        EditPhone = string.Empty;
        EditEmail = string.Empty;
        EditOrganization = string.Empty;
        EditType = EnumOptions.Find(ContactTypes, ContactType.Other);
        EditIsEmergency = false;
        IsEditing = true;
    }

    [RelayCommand]
    private void StartEditing(Contact? contact)
    {
        if (contact is null)
        {
            return;
        }

        ClearMessages();

        _editing = contact;
        EditName = contact.Name;
        EditPhone = contact.PhoneNumber;
        EditEmail = contact.Email;
        EditOrganization = contact.Organization;
        EditType = EnumOptions.Find(ContactTypes, contact.Type);
        EditIsEmergency = contact.IsEmergencyContact;
        IsEditing = true;
    }

    [RelayCommand]
    private void CancelEditing()
    {
        IsEditing = false;
        ClearMessages();
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var succeeded = await RunGuardedAsync(
            async () =>
            {
                _editing.Name = EditName?.Trim() ?? string.Empty;
                _editing.PhoneNumber = EditPhone?.Trim() ?? string.Empty;
                _editing.Email = EditEmail?.Trim() ?? string.Empty;
                _editing.Organization = EditOrganization?.Trim() ?? string.Empty;
                _editing.Type = EditType?.Value ?? ContactType.Other;
                _editing.IsEmergencyContact = EditIsEmergency;

                var validation = await _contacts.SaveAsync(_editing, cancellationToken).ConfigureAwait(true);

                if (!validation.IsValid)
                {
                    ShowValidationErrors(validation);
                    return;
                }

                IsEditing = false;
                await LoadAsync(cancellationToken).ConfigureAwait(true);
            },
            LocalizationKeys.Error_Generic,
            cancellationToken).ConfigureAwait(true);

        if (succeeded && !HasError)
        {
            StatusMessage = Text(LocalizationKeys.Action_Save);
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(Contact? contact)
    {
        if (contact is null)
        {
            return;
        }

        var confirmed = await _navigation.ConfirmAsync(
            Text(LocalizationKeys.Action_Delete),
            contact.Name,
            Text(LocalizationKeys.Action_Delete),
            Text(LocalizationKeys.Action_Cancel)).ConfigureAwait(true);

        if (!confirmed)
        {
            return;
        }

        await RunGuardedAsync(
            async () =>
            {
                await _contacts.DeleteAsync(contact.Id).ConfigureAwait(true);
                await LoadAsync(CancellationToken.None).ConfigureAwait(true);
            },
            LocalizationKeys.Error_Generic).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task CallAsync(Contact? contact)
    {
        if (contact is null || string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            return;
        }

        await _navigation.DialAsync(contact.PhoneNumber).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task EmailAsync(Contact? contact)
    {
        if (contact is null || string.IsNullOrWhiteSpace(contact.Email))
        {
            return;
        }

        await _navigation.ComposeEmailAsync(contact.Email).ConfigureAwait(true);
    }
}
