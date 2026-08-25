using System.Globalization;

namespace JPN_Path.Converters;

/// <summary>Inverts a boolean, so one flag can drive two mutually exclusive views.</summary>
public sealed class InvertBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not bool flag || !flag;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not bool flag || !flag;
}

/// <summary>True when a string has content, for showing a label only when it says something.</summary>
public sealed class StringNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("This converter is one way.");
}

/// <summary>
/// Maps a requirement level or status name to its colour. Colour is always paired
/// with a glyph and a text label in the views, never used on its own.
/// </summary>
public sealed class StatusColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value?.ToString() ?? string.Empty;

        var resourceKey = key switch
        {
            "Required" => "StatusRequired",
            "Conditional" => "StatusConditional",
            "ConfirmWithAuthority" => "StatusConfirm",
            "Recommended" => "StatusRecommended",
            _ => "StatusNeutral"
        };

        if (Application.Current?.Resources.TryGetValue(resourceKey, out var resource) == true
            && resource is Color color)
        {
            return color;
        }

        return Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("This converter is one way.");
}

/// <summary>
/// True when the current step index matches the one this view belongs to. Keeps the
/// wizard in one page so the whole form is bound once and validated in one place.
/// </summary>
public sealed class StepVisibleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int current)
        {
            return false;
        }

        return int.TryParse(parameter?.ToString(), out var step) && current == step;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("This converter is one way.");
}
