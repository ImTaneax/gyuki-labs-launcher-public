using System.Globalization;
using System.Windows.Data;

namespace GyukiLabs.Launcher.Converters;

/// <summary>Shows <c>ConverterParameter</c> for a null, empty or "Unknown" value (an honest "Not connected").</summary>
public sealed class EmptyToConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value?.ToString();
        return string.IsNullOrWhiteSpace(text) || string.Equals(text, "Unknown", StringComparison.OrdinalIgnoreCase)
            ? parameter?.ToString() ?? string.Empty
            : text;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>True when the value is null, empty or "Unknown" (for showing empty states).</summary>
public sealed class IsEmptyConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value?.ToString();
        var empty = value is bool b ? !b : value is int n ? n == 0 : string.IsNullOrWhiteSpace(text) || string.Equals(text, "Unknown", StringComparison.OrdinalIgnoreCase);
        var visible = Invert ? !empty : empty;
        return targetType == typeof(System.Windows.Visibility)
            ? visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed
            : visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
