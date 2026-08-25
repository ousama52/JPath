using System.Globalization;
using System.Reflection;
using System.Resources;

namespace JpnPath.Core.Localization;

/// <summary>
/// Access to the embedded string resources. The neutral resource is English, with
/// Japanese and Burmese satellite resources. A key with no translation for the
/// current culture falls back to the neutral text rather than rendering blank.
/// </summary>
public static class AppResources
{
    private const string BaseName = "JpnPath.Core.Localization.AppResources";

    private static readonly ResourceManager Manager =
        new(BaseName, typeof(AppResources).GetTypeInfo().Assembly);

    /// <summary>The resource manager, exposed so tests can probe specific cultures.</summary>
    public static ResourceManager ResourceManager => Manager;

    /// <summary>
    /// Returns the text for a key in the given culture, or the key itself when the
    /// resource is missing. Returning the key makes a gap visible in the UI and in
    /// tests instead of silently showing nothing.
    /// </summary>
    public static string GetString(string key, CultureInfo? culture = null)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        try
        {
            return Manager.GetString(key, culture ?? CultureInfo.CurrentUICulture) ?? key;
        }
        catch (MissingManifestResourceException)
        {
            return key;
        }
    }

    /// <summary>Formats a resource that contains placeholders such as {0}.</summary>
    public static string Format(string key, CultureInfo? culture, params object?[] arguments)
    {
        var template = GetString(key, culture);

        if (arguments.Length == 0)
        {
            return template;
        }

        try
        {
            return string.Format(culture ?? CultureInfo.CurrentUICulture, template, arguments);
        }
        catch (FormatException)
        {
            // A malformed template must not crash a screen.
            return template;
        }
    }

    /// <summary>True when the key exists in the neutral resource set.</summary>
    public static bool Exists(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        try
        {
            return Manager.GetString(key, CultureInfo.InvariantCulture) is not null;
        }
        catch (MissingManifestResourceException)
        {
            return false;
        }
    }
}
