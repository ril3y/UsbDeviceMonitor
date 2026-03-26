using UsbDeviceMonitor.Core.Enums;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Entities;

/// <summary>
/// Represents a USB device with its identifying information and current state.
/// </summary>
public sealed class UsbDevice : IEquatable<UsbDevice>
{
    /// <summary>
    /// Gets the unique identifier for this device.
    /// </summary>
    public DeviceId Id { get; }

    /// <summary>
    /// Gets the friendly name of the device.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the device description.
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Gets the categorized type of the device.
    /// </summary>
    public DeviceType DeviceType { get; }

    /// <summary>
    /// Gets the vendor and product identifiers.
    /// </summary>
    public VendorProductId VendorProductId { get; }

    /// <summary>
    /// Gets the COM port name for serial devices, if applicable.
    /// </summary>
    public string? ComPort { get; private set; }

    /// <summary>
    /// Gets the current connection status.
    /// </summary>
    public DeviceStatus Status { get; private set; }

    /// <summary>
    /// Gets the timestamp of the last status change.
    /// </summary>
    public DateTime LastStatusChange { get; private set; }

    /// <summary>
    /// Gets the timestamp when this device was first observed.
    /// </summary>
    public DateTime? FirstSeenAt { get; }

    private UsbDevice(
        DeviceId id,
        string name,
        string description,
        DeviceType deviceType,
        VendorProductId vendorProductId,
        string? comPort,
        DeviceStatus status,
        DateTime lastStatusChange,
        DateTime? firstSeenAt)
    {
        Id = id;
        Name = name;
        Description = description;
        DeviceType = deviceType;
        VendorProductId = vendorProductId;
        ComPort = comPort;
        Status = status;
        LastStatusChange = lastStatusChange;
        FirstSeenAt = firstSeenAt;
    }

    /// <summary>
    /// Creates a new USB device instance.
    /// </summary>
    /// <param name="deviceInstanceId">The Windows device instance ID.</param>
    /// <param name="name">The friendly name of the device.</param>
    /// <param name="description">The device description.</param>
    /// <param name="deviceType">The categorized type of the device.</param>
    /// <param name="vendorId">The USB Vendor ID.</param>
    /// <param name="productId">The USB Product ID.</param>
    /// <param name="comPort">The COM port name for serial devices.</param>
    /// <returns>A new UsbDevice instance.</returns>
    /// <exception cref="ArgumentException">Thrown when deviceInstanceId or name is null or whitespace.</exception>
    public static UsbDevice Create(
        string deviceInstanceId,
        string name,
        string description,
        DeviceType deviceType,
        ushort vendorId,
        ushort productId,
        string? comPort = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var now = DateTime.UtcNow;
        return new UsbDevice(
            DeviceId.From(deviceInstanceId),
            name,
            description ?? string.Empty,
            deviceType,
            VendorProductId.Create(vendorId, productId),
            comPort,
            DeviceStatus.Connected,
            now,
            now);
    }

    /// <summary>
    /// Marks the device as connected.
    /// </summary>
    public void MarkConnected()
    {
        if (Status == DeviceStatus.Connected)
        {
            return;
        }

        Status = DeviceStatus.Connected;
        LastStatusChange = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the device as disconnected.
    /// </summary>
    public void MarkDisconnected()
    {
        if (Status == DeviceStatus.Disconnected)
        {
            return;
        }

        Status = DeviceStatus.Disconnected;
        LastStatusChange = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the COM port assignment.
    /// </summary>
    /// <param name="comPort">The new COM port name, or null if not applicable.</param>
    public void UpdateComPort(string? comPort)
    {
        ComPort = comPort;
    }

    /// <summary>
    /// Updates the device name.
    /// </summary>
    /// <param name="name">The new device name.</param>
    public void UpdateName(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            Name = name;
        }
    }

    /// <summary>
    /// Updates the device description.
    /// </summary>
    /// <param name="description">The new description.</param>
    public void UpdateDescription(string description)
    {
        Description = description ?? string.Empty;
    }

    /// <inheritdoc />
    public bool Equals(UsbDevice? other) => other is not null && Id == other.Id;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as UsbDevice);

    /// <inheritdoc />
    public override int GetHashCode() => Id.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => $"{Name} ({Id})";

    /// <summary>
    /// Equality operator.
    /// </summary>
    public static bool operator ==(UsbDevice? left, UsbDevice? right) =>
        left is null ? right is null : left.Equals(right);

    /// <summary>
    /// Inequality operator.
    /// </summary>
    public static bool operator !=(UsbDevice? left, UsbDevice? right) => !(left == right);
}
