using UsbDeviceMonitor.Core.Events;

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Monitors USB device connections and disconnections in real-time.
/// </summary>
public interface IDeviceWatcher : IAsyncDisposable
{
    /// <summary>
    /// Raised when a USB device is connected.
    /// </summary>
    event EventHandler<DeviceConnectedEvent>? DeviceConnected;

    /// <summary>
    /// Raised when a USB device is disconnected.
    /// </summary>
    event EventHandler<DeviceDisconnectedEvent>? DeviceDisconnected;

    /// <summary>
    /// Starts monitoring for device changes.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops monitoring for device changes.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets whether the watcher is currently monitoring.
    /// </summary>
    bool IsMonitoring { get; }
}
