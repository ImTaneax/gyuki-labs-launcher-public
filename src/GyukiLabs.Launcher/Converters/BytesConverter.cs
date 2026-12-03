using System.Globalization;
using System.Windows.Data;

namespace GyukiLabs.Launcher.Converters;

/// <summary>A byte count as "15.7 GB" (binary units); empty when unknown.</summary>
public sealed class BytesConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double bytes = value switch
        {
            ulong u => u,
            long l => l,
            int i => i,
            double d => d,
            _ => 0,
        };
        if (bytes <= 0) return "unknown";
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        var unit = 0;
        while (bytes >= 1024 && unit < units.Length - 1) { bytes /= 1024; unit++; }
        return bytes.ToString(unit == 0 ? "0" : "0.0", culture) + " " + units[unit];
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
