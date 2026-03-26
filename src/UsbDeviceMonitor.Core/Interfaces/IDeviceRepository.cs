using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Repository for tracking known devices and their state.
/// </summary>
public interface IDeviceRepository
{
    /// <summary>
    /// Gets all known devices.
    /// </summary>
    /// <returns>A read-only collection of all tracked devices.</returns>
    IReadOnlyCollection<UsbDevice> GetAllDevices();

    /// <summary>
    /// Gets a device by its ID.
    /// </summary>
    /// <param name="id">The device ID.</param>
    /// <returns>The device if found, or null.</returns>
    UsbDevice? GetById(DeviceId id);

    /// <summary>
    /// Adds or updates a device in the repository.
    /// </summary>
    /// <param name="device">The device to add or update.</param>
    void AddOrUpdate(UsbDevice device);

    /// <summary>
    /// Removes a device from the repository.
    /// </summary>
    /// <param name="id">The device ID to remove.</param>
    void Remove(DeviceId id);

    /// <summary>
    /// Clears all devices from the repository.
    /// </summary>
    void Clear();
}
