using System.Globalization;
using System.Windows.Data;
using UsbDeviceMonitor.Core.Enums;

namespace UsbDeviceMonitor.Wpf.Converters;

/// <summary>
/// Converts a DeviceType to the appropriate icon resource.
/// </summary>
public class DeviceTypeToIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DeviceType deviceType)
        {
            return System.Windows.Application.Current.TryFindResource("GenericDeviceIcon");
        }

        var resourceKey = deviceType switch
        {
            DeviceType.SerialPort => "SerialPortIcon",
            DeviceType.Hub => "UsbHubIcon",
            DeviceType.MassStorage => "StorageIcon",
            DeviceType.HumanInterfaceDevice => "HidIcon",
            DeviceType.AudioDevice => "AudioIcon",
            _ => "UsbDeviceIcon"
        };

        return System.Windows.Application.Current.TryFindResource(resourceKey)
            ?? System.Windows.Application.Current.TryFindResource("GenericDeviceIcon");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
