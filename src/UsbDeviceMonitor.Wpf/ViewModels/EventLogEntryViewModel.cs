using CommunityToolkit.Mvvm.ComponentModel;
using UsbDeviceMonitor.Core.Enums;

namespace UsbDeviceMonitor.Wpf.ViewModels;

/// <summary>
/// Represents a single event in the device activity history.
/// </summary>
public sealed partial class EventLogEntryViewModel : ObservableObject
{
    /// <summary>
    /// Gets the timestamp of the event.
    /// </summary>
    public DateTime Timestamp { get; }

    /// <summary>
    /// Gets the type of event (Connected/Disconnected).
    /// </summary>
    public string EventType { get; }

    /// <summary>
    /// Gets whether this is a connection event.
    /// </summary>
    public bool IsConnected { get; }

    /// <summary>
    /// Gets the device name.
    /// </summary>
    public string DeviceName { get; }

    /// <summary>
    /// Gets the device type.
    /// </summary>
    public DeviceType DeviceType { get; }

    /// <summary>
    /// Gets the device type display string.
    /// </summary>
    public string DeviceTypeDisplay => DeviceType switch
    {
        DeviceType.SerialPort => "Serial Port",
        DeviceType.MassStorage => "Mass Storage",
        DeviceType.HumanInterfaceDevice => "HID",
        DeviceType.Hub => "USB Hub",
        DeviceType.AudioDevice => "Audio",
        DeviceType.VideoDevice => "Video",
        DeviceType.Printer => "Printer",
        DeviceType.NetworkAdapter => "Network",
        _ => "USB Device"
    };

    /// <summary>
    /// Gets the COM port if applicable.
    /// </summary>
    public string? ComPort { get; }

    /// <summary>
    /// Gets whether this device has a COM port.
    /// </summary>
    public bool HasComPort => !string.IsNullOrEmpty(ComPort);

    /// <summary>
    /// Gets the vendor ID.
    /// </summary>
    public string VendorId { get; }

    /// <summary>
    /// Gets the product ID.
    /// </summary>
    public string ProductId { get; }

    /// <summary>
    /// Gets the device ID.
    /// </summary>
    public string DeviceId { get; }

    /// <summary>
    /// Gets or sets whether this entry is highlighted (recently added).
    /// </summary>
    [ObservableProperty]
    private bool _isHighlighted;

    public EventLogEntryViewModel(
        DateTime timestamp,
        bool isConnected,
        string deviceName,
        DeviceType deviceType,
        string? comPort,
        string vendorId,
        string productId,
        string deviceId)
    {
        Timestamp = timestamp;
        IsConnected = isConnected;
        EventType = isConnected ? "Connected" : "Disconnected";
        DeviceName = deviceName;
        DeviceType = deviceType;
        ComPort = comPort;
        VendorId = vendorId;
        ProductId = productId;
        DeviceId = deviceId;
        IsHighlighted = true;
    }

    /// <summary>
    /// Gets all event information as text for clipboard.
    /// </summary>
    public string GetFullInfoText()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Event: {EventType}");
        sb.AppendLine($"Time: {Timestamp:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Device: {DeviceName}");
        sb.AppendLine($"Type: {DeviceTypeDisplay}");
        if (HasComPort)
            sb.AppendLine($"COM Port: {ComPort}");
        sb.AppendLine($"VID: {VendorId}");
        sb.AppendLine($"PID: {ProductId}");
        return sb.ToString().TrimEnd();
    }
}
