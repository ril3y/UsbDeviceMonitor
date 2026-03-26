using System.Management;
using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Enums;
using UsbDeviceMonitor.Core.Events;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Infrastructure.DeviceMonitoring;

/// <summary>
/// WMI-based implementation of <see cref="IDeviceWatcher"/>.
/// Uses Win32_DeviceChangeEvent for real-time monitoring.
/// </summary>
public sealed class WmiDeviceWatcher : IDeviceWatcher
{
    private readonly IDeviceEnumerator _deviceEnumerator;
    private readonly ILogger<WmiDeviceWatcher> _logger;
    private ManagementEventWatcher? _insertWatcher;
    private ManagementEventWatcher? _removeWatcher;
    private readonly HashSet<DeviceId> _knownDevices = new();
    private readonly Dictionary<DeviceId, UsbDevice> _deviceCache = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly object _eventLock = new();
    private bool _isMonitoring;
    private bool _disposed;

    /// <inheritdoc />
    public event EventHandler<DeviceConnectedEvent>? DeviceConnected;

    /// <inheritdoc />
    public event EventHandler<DeviceDisconnectedEvent>? DeviceDisconnected;

    /// <inheritdoc />
    public bool IsMonitoring => _isMonitoring;

    /// <summary>
    /// Initializes a new instance of the <see cref="WmiDeviceWatcher"/> class.
    /// </summary>
    public WmiDeviceWatcher(
        IDeviceEnumerator deviceEnumerator,
        ILogger<WmiDeviceWatcher> logger)
    {
        _deviceEnumerator = deviceEnumerator ?? throw new ArgumentNullException(nameof(deviceEnumerator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            if (_isMonitoring)
            {
                _logger.LogWarning("Device watcher is already monitoring");
                return;
            }

            // Snapshot current devices
            var currentDevices = await _deviceEnumerator.GetConnectedDevicesAsync(cancellationToken);
            lock (_eventLock)
            {
                _knownDevices.Clear();
                _deviceCache.Clear();

                foreach (var device in currentDevices)
                {
                    _knownDevices.Add(device.Id);
                    _deviceCache[device.Id] = device;
                }
            }

            _logger.LogDebug("Initial device snapshot: {Count} devices", _knownDevices.Count);

            // WQL query for USB device insertion
            var insertQuery = new WqlEventQuery(
                "__InstanceCreationEvent",
                TimeSpan.FromSeconds(1),
                "TargetInstance ISA 'Win32_USBControllerDevice'");

            _insertWatcher = new ManagementEventWatcher(insertQuery);
            _insertWatcher.EventArrived += OnDeviceInserted;
            _insertWatcher.Start();

            // WQL query for USB device removal
            var removeQuery = new WqlEventQuery(
                "__InstanceDeletionEvent",
                TimeSpan.FromSeconds(1),
                "TargetInstance ISA 'Win32_USBControllerDevice'");

            _removeWatcher = new ManagementEventWatcher(removeQuery);
            _removeWatcher.EventArrived += OnDeviceRemoved;
            _removeWatcher.Start();

            _isMonitoring = true;
            _logger.LogInformation("WMI device watcher started");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start WMI device watcher");
            StopWatchers();
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            StopWatchers();
            _isMonitoring = false;
            _logger.LogInformation("WMI device watcher stopped");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private void OnDeviceInserted(object sender, EventArrivedEventArgs e)
    {
        // Use Task.Run to avoid blocking the WMI event thread
        _ = Task.Run(async () =>
        {
            try
            {
                // Small delay to allow device to fully initialize
                await Task.Delay(500);

                var devices = await _deviceEnumerator.GetConnectedDevicesAsync();

                lock (_eventLock)
                {
                    foreach (var device in devices)
                    {
                        if (_knownDevices.Add(device.Id))
                        {
                            _deviceCache[device.Id] = device;

                            _logger.LogDebug(
                                "Device inserted: {DeviceName} ({DeviceId})",
                                device.Name,
                                device.Id);

                            DeviceConnected?.Invoke(this, new DeviceConnectedEvent
                            {
                                DeviceId = device.Id,
                                DeviceName = device.Name,
                                Device = device
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing device insertion event");
            }
        });
    }

    private void OnDeviceRemoved(object sender, EventArrivedEventArgs e)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                // Small delay to ensure device is fully removed
                await Task.Delay(200);

                var currentDevices = await _deviceEnumerator.GetConnectedDevicesAsync();
                var currentIds = currentDevices.Select(d => d.Id).ToHashSet();

                lock (_eventLock)
                {
                    var removedIds = _knownDevices.Where(id => !currentIds.Contains(id)).ToList();

                    foreach (var removedId in removedIds)
                    {
                        _knownDevices.Remove(removedId);

                        // Try to get cached device info, or create placeholder
                        var device = _deviceCache.TryGetValue(removedId, out var cached)
                            ? cached
                            : CreatePlaceholderDevice(removedId);

                        device.MarkDisconnected();

                        _logger.LogDebug(
                            "Device removed: {DeviceName} ({DeviceId})",
                            device.Name,
                            removedId);

                        DeviceDisconnected?.Invoke(this, new DeviceDisconnectedEvent
                        {
                            DeviceId = removedId,
                            DeviceName = device.Name,
                            Device = device
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing device removal event");
            }
        });
    }

    private static UsbDevice CreatePlaceholderDevice(DeviceId deviceId)
    {
        var device = UsbDevice.Create(
            deviceId.Value,
            "Unknown Device",
            string.Empty,
            DeviceType.Unknown,
            0,
            0);
        device.MarkDisconnected();
        return device;
    }

    private void StopWatchers()
    {
        if (_insertWatcher is not null)
        {
            _insertWatcher.EventArrived -= OnDeviceInserted;
            try
            {
                _insertWatcher.Stop();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error stopping insert watcher");
            }
            _insertWatcher.Dispose();
            _insertWatcher = null;
        }

        if (_removeWatcher is not null)
        {
            _removeWatcher.EventArrived -= OnDeviceRemoved;
            try
            {
                _removeWatcher.Stop();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error stopping remove watcher");
            }
            _removeWatcher.Dispose();
            _removeWatcher = null;
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await StopAsync();
        _semaphore.Dispose();

        _logger.LogDebug("WMI device watcher disposed");
    }
}
