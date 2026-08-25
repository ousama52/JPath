using System.Globalization;
using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;

namespace JpnPath.Core.Services;

public sealed class LocalizationService : ILocalizationService
{
    /// <summary>Setting key for the language the user chose.</summary>
    public const string LanguageSettingKey = "app.language";

    private readonly LocalizationResourceManager _resources;
    private readonly ISettingsRepository _settings;
    private readonly ILanguageCache? _cache;

    public LocalizationService(ISettingsRepository settings)
        : this(settings, LocalizationResourceManager.Current, cache: null)
    {
    }

    public LocalizationService(ISettingsRepository settings, LocalizationResourceManager resources)
        : this(settings, resources, cache: null)
    {
    }

    public LocalizationService(
        ISettingsRepository settings,
        LocalizationResourceManager resources,
        ILanguageCache? cache)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _cache = cache;
    }

    public AppLanguage CurrentLanguage => _resources.Language;

    public CultureInfo CurrentCulture => _resources.Culture;

    public string Get(string key) => _resources[key];

    public string Format(string key, params object?[] arguments) => _resources.Format(key, arguments);

    public string GetEnumName<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var key = typeof(TEnum).Name + "_" + value.ToString();
        var text = _resources[key];

        // Get returns the key when a resource is missing; fall back to the raw name.
        return string.Equals(text, key, StringComparison.Ordinal) ? value.ToString() : text;
    }

    public async Task SetLanguageAsync(AppLanguage language, CancellationToken cancellationToken = default)
    {
        _resources.SetLanguage(language);

        // The cache is written first: it is what the next launch reads before the
        // database is available.
        _cache?.Write(language);

        await _settings
            .SetAsync(LanguageSettingKey, language.ToString(), cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<AppLanguage> LoadSavedLanguageAsync(CancellationToken cancellationToken = default)
    {
        var stored = await _settings.GetAsync(LanguageSettingKey, cancellationToken).ConfigureAwait(false);

        if (Enum.TryParse<AppLanguage>(stored, out var language))
        {
            _resources.SetLanguage(language);

            // Keeps the cache correct after a restore from a backup.
            _cache?.Write(language);

            return language;
        }

        // No saved choice: follow the device, defaulting to English.
        var deviceLanguage = LocalizationResourceManager.FromCulture(CultureInfo.CurrentUICulture);
        _resources.SetLanguage(deviceLanguage);
        return deviceLanguage;
    }
}
