using UsbDeviceMonitor.Core.Enums;

namespace UsbDeviceMonitor.Application.Settings;

/// <summary>
/// Configuration settings for the USB device monitor.
/// </summary>
public sealed class MonitorSettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Monitor";

    /// <summary>
    /// Gets or sets the duration in seconds to show the connection/disconnection indicator.
    /// </summary>
    public int IndicatorDurationSeconds { get; set; } = 5;

    /// <summary>
    /// Gets or sets whether to show system tray notifications.
    /// </summary>
    public bool ShowNotifications { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to minimize to system tray instead of taskbar.
    /// </summary>
    public bool MinimizeToTray { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to start the application with Windows.
    /// </summary>
    public bool StartWithWindows { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of events to keep in history.
    /// </summary>
    public int MaxHistoryEvents { get; set; } = 100;

    /// <summary>
    /// Gets or sets the device types to monitor. Empty list means all types.
    /// </summary>
    public List<DeviceType> FilteredDeviceTypes { get; set; } = new();

    /// <summary>
    /// Gets or sets whether to show disconnected devices in the list.
    /// </summary>
    public bool ShowDisconnectedDevices { get; set; } = true;

    /// <summary>
    /// Gets or sets the duration in seconds to keep disconnected devices visible.
    /// Zero means keep forever until manual refresh.
    /// </summary>
    public int DisconnectedDeviceRetentionSeconds { get; set; }
}
