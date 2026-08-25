using JpnPath.Core.Localization;

namespace JPN_Path.Localization;

/// <summary>
/// The localization mechanism XAML uses: {loc:Translate Key}. It returns a binding
/// to the resource manager rather than a fixed string, so switching language
/// refreshes every label in place without rebuilding the pages.
/// </summary>
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
    /// <summary>The resource key. Use the constants in LocalizationKeys from C#.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Optional format string applied to the resolved text.</summary>
    public string? StringFormat { get; set; }

    public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
        new Binding
        {
            // The indexer on the resource manager resolves the key for the current culture.
            Path = $"[{Key}]",
            Mode = BindingMode.OneWay,
            Source = LocalizationResourceManager.Current,
            StringFormat = StringFormat
        };

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
        ProvideValue(serviceProvider);
}
