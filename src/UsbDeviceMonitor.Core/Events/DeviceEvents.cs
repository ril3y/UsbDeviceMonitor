using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Events;

/// <summary>
/// Base class for all device-related events.
/// </summary>
public abstract record DeviceEventBase
{
    /// <summary>
    /// Gets the unique identifier of the affected device.
    /// </summary>
    public required DeviceId DeviceId { get; init; }

    /// <summary>
    /// Gets the friendly name of the device at the time of the event.
    /// </summary>
    public required string DeviceName { get; init; }

    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event raised when a USB device is connected.
/// </summary>
public sealed record DeviceConnectedEvent : DeviceEventBase
{
    /// <summary>
    /// Gets the device that was connected.
    /// </summary>
    public required UsbDevice Device { get; init; }
}

/// <summary>
/// Event raised when a USB device is disconnected.
/// </summary>
public sealed record DeviceDisconnectedEvent : DeviceEventBase
{
    /// <summary>
    /// Gets the device that was disconnected.
    /// </summary>
    public required UsbDevice Device { get; init; }
}

/// <summary>
/// Event raised when a device's properties are updated.
/// </summary>
public sealed record DeviceUpdatedEvent : DeviceEventBase
{
    /// <summary>
    /// Gets the device with updated properties.
    /// </summary>
    public required UsbDevice Device { get; init; }

    /// <summary>
    /// Gets the previous COM port assignment, if it changed.
    /// </summary>
    public string? PreviousComPort { get; init; }

    /// <summary>
    /// Gets the previous device name, if it changed.
    /// </summary>
    public string? PreviousName { get; init; }
}
