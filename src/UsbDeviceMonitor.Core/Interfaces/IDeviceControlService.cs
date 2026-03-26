namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Service for controlling USB devices (enable, disable, reset).
/// </summary>
public interface IDeviceControlService
{
    /// <summary>
    /// Resets a device by disabling and re-enabling it.
    /// This releases any open handles to the device's COM port.
    /// Requires administrator privileges.
    /// </summary>
    /// <param name="deviceInstanceId">The device instance ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the device was successfully reset, false otherwise.</returns>
    Task<bool> ResetDeviceAsync(string deviceInstanceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if the current process has administrator privileges.
    /// </summary>
    bool IsRunningAsAdmin { get; }
}
