using System.ComponentModel;
using System.Globalization;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Localization;

/// <summary>
/// The binding source XAML uses for localized text. The indexer means a view can
/// bind to a key, and changing the language raises one change notification that
/// refreshes every bound label without rebuilding the pages.
/// </summary>
public sealed class LocalizationResourceManager : INotifyPropertyChanged
{
    private CultureInfo _culture = CultureInfo.CurrentUICulture;

    public static LocalizationResourceManager Current { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after the language changes, so services can react.</summary>
    public event EventHandler<CultureInfo>? CultureChanged;

    public CultureInfo Culture => _culture;

    public AppLanguage Language => FromCulture(_culture);

    /// <summary>Localized text for a key. Bound from XAML as {loc:Translate Key}.</summary>
    public string this[string key] => AppResources.GetString(key, _culture);

    public string Format(string key, params object?[] arguments) =>
        AppResources.Format(key, _culture, arguments);

    public void SetLanguage(AppLanguage language) => SetCulture(ToCulture(language));

    public void SetCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        if (string.Equals(_culture.Name, culture.Name, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _culture = culture;

        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // An empty property name tells every binding on this source to re-read.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        CultureChanged?.Invoke(this, culture);
    }

    public static CultureInfo ToCulture(AppLanguage language) => language switch
    {
        AppLanguage.Japanese => new CultureInfo("ja"),
        AppLanguage.Burmese => new CultureInfo("my"),
        _ => new CultureInfo("en")
    };

    public static AppLanguage FromCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        var name = culture.TwoLetterISOLanguageName;

        return name switch
        {
            "ja" => AppLanguage.Japanese,
            "my" => AppLanguage.Burmese,
            _ => AppLanguage.English
        };
    }
}
