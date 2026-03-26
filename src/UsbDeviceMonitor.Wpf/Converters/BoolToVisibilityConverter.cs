using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts boolean values to <see cref="Visibility"/>.
/// </summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    /// <summary>
    /// Gets or sets whether to invert the conversion.
    /// </summary>
    public bool Invert { get; set; }

    /// <summary>
    /// Gets or sets the visibility to use when the value is false (or true when inverted).
    /// </summary>
    public Visibility FalseVisibility { get; set; } = Visibility.Collapsed;

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var boolValue = value switch
        {
            bool b => b,
            string s => !string.IsNullOrEmpty(s),
            null => false,
            _ => true
        };

        if (Invert)
        {
            boolValue = !boolValue;
        }

        return boolValue ? Visibility.Visible : FalseVisibility;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var visibility = value is Visibility v ? v : Visibility.Collapsed;
        var result = visibility == Visibility.Visible;
        return Invert ? !result : result;
    }
}
