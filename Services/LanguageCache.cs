using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.Services;

/// <summary>
/// Stores the chosen language in the platform preference store, which can be read
/// synchronously before the database is open. Only the language name is kept, so
/// nothing personal lives outside the local database.
/// </summary>
public sealed class LanguageCache : ILanguageCache
{
    private const string Key = "app.language";

    private readonly ILogger<LanguageCache> _logger;

    public LanguageCache(ILogger<LanguageCache> logger)
    {
        _logger = logger;
    }

    public AppLanguage? Read()
    {
        try
        {
            var stored = Preferences.Default.Get(Key, string.Empty);

            return Enum.TryParse<AppLanguage>(stored, out var language) ? language : null;
        }
        catch (Exception exception)
        {
            // A missing preference store must not stop the app from starting.
            _logger.LogWarning(exception, "The saved language could not be read.");
            return null;
        }
    }

    public void Write(AppLanguage language)
    {
        try
        {
            Preferences.Default.Set(Key, language.ToString());
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The chosen language could not be cached.");
        }
    }
}
