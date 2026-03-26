using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Enumerates currently connected USB devices.
/// </summary>
public interface IDeviceEnumerator
{
    /// <summary>
    /// Gets all currently connected USB devices.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A read-only list of connected USB devices.</returns>
    Task<IReadOnlyList<UsbDevice>> GetConnectedDevicesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific device by its ID.
    /// </summary>
    /// <param name="deviceId">The device ID to look up.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The device if found, or null.</returns>
    Task<UsbDevice?> GetDeviceByIdAsync(
        DeviceId deviceId,
        CancellationToken cancellationToken = default);
}
