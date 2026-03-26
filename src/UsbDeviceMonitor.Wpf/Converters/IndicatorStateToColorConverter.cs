using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using UsbDeviceMonitor.Wpf.ViewModels;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts <see cref="IndicatorState"/> to a brush color.
/// </summary>
public sealed class IndicatorStateToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush ConnectedBrush = new(Color.FromRgb(76, 175, 80));    // Green #4CAF50
    private static readonly SolidColorBrush DisconnectedBrush = new(Color.FromRgb(244, 67, 54)); // Red #F44336
    private static readonly SolidColorBrush NormalBrush = new(Color.FromRgb(158, 158, 158));     // Gray #9E9E9E

    static IndicatorStateToColorConverter()
    {
        ConnectedBrush.Freeze();
        DisconnectedBrush.Freeze();
        NormalBrush.Freeze();
    }

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            IndicatorState.Connected => ConnectedBrush,
            IndicatorState.Disconnected => DisconnectedBrush,
            _ => NormalBrush
        };
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
