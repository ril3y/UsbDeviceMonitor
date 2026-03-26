using System.Globalization;
using System.Windows.Data;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts a boolean monitoring state to status text.
/// </summary>
public sealed class BoolToStatusTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isMonitoring)
        {
            return isMonitoring ? "Monitoring" : "Stopped";
        }
        return "Unknown";
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
