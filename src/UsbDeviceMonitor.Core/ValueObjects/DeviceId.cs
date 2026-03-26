namespace UsbDeviceMonitor.Core.ValueObjects;

/// <summary>
/// Strongly-typed identifier for a USB device based on its Windows device instance ID.
/// </summary>
/// <remarks>
/// Device instance IDs are unique identifiers assigned by Windows to each device.
/// Example: USB\VID_0403&amp;PID_6001\12345678
/// </remarks>
public readonly record struct DeviceId : IEquatable<DeviceId>
{
    /// <summary>
    /// Gets the underlying device instance ID value.
    /// </summary>
    public string Value { get; }

    private DeviceId(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Creates a new DeviceId from a device instance ID string.
    /// </summary>
    /// <param name="deviceInstanceId">The Windows device instance ID.</param>
    /// <returns>A new DeviceId value object.</returns>
    /// <exception cref="ArgumentException">Thrown when deviceInstanceId is null or whitespace.</exception>
    public static DeviceId From(string deviceInstanceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceInstanceId);
        return new DeviceId(deviceInstanceId.ToUpperInvariant());
    }

    /// <summary>
    /// Returns the device instance ID as a string.
    /// </summary>
    public override string ToString() => Value;

    /// <summary>
    /// Implicit conversion to string.
    /// </summary>
    public static implicit operator string(DeviceId id) => id.Value;
}
