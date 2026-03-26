using System.Collections.ObjectModel;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Events;

namespace UsbDeviceMonitor.Application.Services;

/// <summary>
/// Orchestrates device monitoring, maintaining the device list and raising events.
/// </summary>
public interface IDeviceMonitorService : IAsyncDisposable
{
    /// <summary>
    /// Gets a read-only observable collection of all known devices.
    /// </summary>
    ReadOnlyObservableCollection<UsbDevice> Devices { get; }

    /// <summary>
    /// Raised when a device connects.
    /// </summary>
    event EventHandler<DeviceConnectedEvent>? DeviceConnected;

    /// <summary>
    /// Raised when a device disconnects.
    /// </summary>
    event EventHandler<DeviceDisconnectedEvent>? DeviceDisconnected;

    /// <summary>
    /// Starts monitoring and performs initial enumeration.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops monitoring.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forces a refresh of the device list.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets whether monitoring is active.
    /// </summary>
    bool IsMonitoring { get; }
}
