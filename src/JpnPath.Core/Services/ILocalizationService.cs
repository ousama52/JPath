using System.Globalization;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Services;

/// <summary>
/// Localized text for code that is not a XAML binding: services building warning
/// messages, notification bodies and display names for enums.
/// </summary>
public interface ILocalizationService
{
    AppLanguage CurrentLanguage { get; }

    CultureInfo CurrentCulture { get; }

    string Get(string key);

    string Format(string key, params object?[] arguments);

    /// <summary>Display name for an enum value, resolved as TypeName_ValueName.</summary>
    string GetEnumName<TEnum>(TEnum value) where TEnum : struct, Enum;

    Task SetLanguageAsync(AppLanguage language, CancellationToken cancellationToken = default);

    Task<AppLanguage> LoadSavedLanguageAsync(CancellationToken cancellationToken = default);
}
