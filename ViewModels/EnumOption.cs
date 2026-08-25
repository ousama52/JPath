using System.Collections.ObjectModel;
using JpnPath.Core.Services;

namespace JPN_Path.ViewModels;

/// <summary>
/// An enum value paired with the label the user sees. A picker bound straight to
/// an enum shows the C# member name, which is neither localized nor meaningful to
/// somebody who does not read English, so every picker binds to these instead.
/// </summary>
public sealed class EnumOption<T> where T : struct, Enum
{
    public EnumOption(T value, string display)
    {
        Value = value;
        Display = display;
    }

    public T Value { get; }

    public string Display { get; }

    /// <summary>Picker renders items through ToString, so the label comes from here.</summary>
    public override string ToString() => Display;
}

/// <summary>Builds and refreshes the option lists that pickers bind to.</summary>
public static class EnumOptions
{
    public static ObservableCollection<EnumOption<T>> Create<T>(
        ILocalizationService localization,
        IEnumerable<T>? values = null) where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(localization);

        var source = values ?? Enum.GetValues<T>();

        return new ObservableCollection<EnumOption<T>>(
            source.Select(v => new EnumOption<T>(v, localization.GetEnumName(v))));
    }

    /// <summary>
    /// Rebuilds the labels after a language change and returns the option matching
    /// the value that was selected, so the choice is not lost.
    /// </summary>
    public static EnumOption<T>? Refresh<T>(
        ObservableCollection<EnumOption<T>> options,
        ILocalizationService localization,
        T? selected) where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(localization);

        var values = options.Select(o => o.Value).ToList();

        options.Clear();

        foreach (var value in values)
        {
            options.Add(new EnumOption<T>(value, localization.GetEnumName(value)));
        }

        return selected is { } current
            ? options.FirstOrDefault(o => EqualityComparer<T>.Default.Equals(o.Value, current))
            : null;
    }

    public static EnumOption<T>? Find<T>(
        IEnumerable<EnumOption<T>> options,
        T value) where T : struct, Enum =>
        options.FirstOrDefault(o => EqualityComparer<T>.Default.Equals(o.Value, value));
}
