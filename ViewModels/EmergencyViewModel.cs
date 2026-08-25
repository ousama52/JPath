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

/// <summary>
/// The emergency screen. The two national numbers are shown first and are always
/// reachable, then the contacts the user saved. Everything here works offline.
/// </summary>
public sealed partial class EmergencyViewModel : BaseViewModel
{
    /// <summary>Police. Published by the National Police Agency.</summary>
    public const string PoliceNumber = "110";

    /// <summary>Fire and ambulance. Published by the Fire and Disaster Management Agency.</summary>
    public const string FireAmbulanceNumber = "119";

    private readonly IContactService _contacts;
    private readonly IPhraseService _phrases;
    private readonly IAppNavigation _navigation;

    public EmergencyViewModel(
        IContactService contacts,
        IPhraseService phrases,
        IAppNavigation navigation,
        ILocalizationService localization,
        ILogger<EmergencyViewModel> logger)
        : base(localization, logger)
    {
        _contacts = contacts;
        _phrases = phrases;
        _navigation = navigation;
    }

    public ObservableCollection<Contact> EmergencyContacts { get; } = [];

    public ObservableCollection<PhraseEntry> EmergencyPhrases { get; } = [];

    public string PoliceText => Text(LocalizationKeys.Emergency_Police);

    public string FireAmbulanceText => Text(LocalizationKeys.Emergency_FireAmbulance);

    public bool HasContacts => EmergencyContacts.Count > 0;

    public override Task OnAppearingAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(cancellationToken);

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunGuardedAsync(
            async () =>
            {
                var contacts = await _contacts.GetEmergencyAsync(cancellationToken).ConfigureAwait(true);

                EmergencyContacts.Clear();

                foreach (var contact in contacts)
                {
                    EmergencyContacts.Add(contact);
                }

                var phrases = await _phrases
                    .SearchAsync(null, PhraseCategory.Emergency, cancellationToken)
                    .ConfigureAwait(true);

                EmergencyPhrases.Clear();

                foreach (var phrase in phrases)
                {
                    EmergencyPhrases.Add(phrase);
                }

                OnPropertyChanged(nameof(HasContacts));
                IsLoaded = true;
            },
            LocalizationKeys.Error_LoadData,
            cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private Task CallPoliceAsync() => DialAsync(PoliceNumber);

    [RelayCommand]
    private Task CallFireAmbulanceAsync() => DialAsync(FireAmbulanceNumber);

    [RelayCommand]
    private async Task CallContactAsync(Contact? contact)
    {
        if (contact is null || string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            return;
        }

        await DialAsync(contact.PhoneNumber).ConfigureAwait(true);
    }

    private async Task DialAsync(string number)
    {
        var dialled = await _navigation.DialAsync(number).ConfigureAwait(true);

        if (!dialled)
        {
            ErrorMessage = Text(LocalizationKeys.Error_Generic);
        }
    }
}
