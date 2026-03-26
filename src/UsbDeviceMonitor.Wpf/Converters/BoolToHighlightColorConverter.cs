using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts a boolean (IsConnected) to a highlight color.
/// </summary>
public class BoolToHighlightColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isConnected)
        {
            // Use theme colors from resources
            var resourceKey = isConnected ? "HighlightConnectedColor" : "HighlightDisconnectedColor";
            if (System.Windows.Application.Current.TryFindResource(resourceKey) is Color color)
            {
                return color;
            }
            // Fallback colors
            return isConnected
                ? Color.FromRgb(232, 245, 233)
                : Color.FromRgb(255, 235, 238);
        }
        return Colors.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
