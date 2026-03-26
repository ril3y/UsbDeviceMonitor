using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using UsbDeviceMonitor.Core.Enums;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts <see cref="DeviceStatus"/> to a brush color for the status badge.
/// </summary>
public sealed class DeviceStatusToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush ConnectedBrush = new(Color.FromRgb(76, 175, 80));    // Green
    private static readonly SolidColorBrush DisconnectedBrush = new(Color.FromRgb(158, 158, 158)); // Gray
    private static readonly SolidColorBrush UnknownBrush = new(Color.FromRgb(255, 193, 7));      // Yellow/Amber

    static DeviceStatusToColorConverter()
    {
        ConnectedBrush.Freeze();
        DisconnectedBrush.Freeze();
        UnknownBrush.Freeze();
    }

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            DeviceStatus.Connected => ConnectedBrush,
            DeviceStatus.Disconnected => DisconnectedBrush,
            _ => UnknownBrush
        };
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
