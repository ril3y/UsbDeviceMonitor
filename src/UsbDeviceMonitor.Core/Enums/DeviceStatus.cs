namespace UsbDeviceMonitor.Core.Enums;

/// <summary>
/// Represents the connection status of a USB device.
/// </summary>
public enum DeviceStatus
{
    /// <summary>
    /// Device status could not be determined.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Device is currently connected and available.
    /// </summary>
    Connected = 1,

    /// <summary>
    /// Device was previously connected but is now disconnected.
    /// </summary>
    Disconnected = 2
}
