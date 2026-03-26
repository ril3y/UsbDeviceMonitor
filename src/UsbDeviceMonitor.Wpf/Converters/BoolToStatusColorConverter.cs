using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts a boolean monitoring state to a status indicator color.
/// </summary>
public sealed class BoolToStatusColorConverter : IValueConverter
{
    private static readonly SolidColorBrush ActiveBrush = new(Color.FromRgb(76, 175, 80));   // Green
    private static readonly SolidColorBrush InactiveBrush = new(Color.FromRgb(158, 158, 158)); // Gray

    static BoolToStatusColorConverter()
    {
        ActiveBrush.Freeze();
        InactiveBrush.Freeze();
    }

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isActive && isActive)
        {
            return ActiveBrush;
        }
        return InactiveBrush;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
