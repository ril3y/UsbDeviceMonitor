using System.Collections.ObjectModel;
using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Events;
using UsbDeviceMonitor.Core.Interfaces;

namespace UsbDeviceMonitor.Application.Services;

/// <summary>
/// Default implementation of <see cref="IDeviceMonitorService"/>.
/// </summary>
public sealed class DeviceMonitorService : IDeviceMonitorService
{
    private readonly IDeviceWatcher _deviceWatcher;
    private readonly IDeviceEnumerator _deviceEnumerator;
    private readonly IDeviceRepository _deviceRepository;
    private readonly IEventHistoryService _eventHistory;
    private readonly ILogger<DeviceMonitorService> _logger;
    private readonly ObservableCollection<UsbDevice> _devices;
    private readonly object _lock = new();
    private bool _disposed;

    /// <inheritdoc />
    public ReadOnlyObservableCollection<UsbDevice> Devices { get; }

    /// <inheritdoc />
    public bool IsMonitoring => _deviceWatcher.IsMonitoring;

    /// <inheritdoc />
    public event EventHandler<DeviceConnectedEvent>? DeviceConnected;

    /// <inheritdoc />
    public event EventHandler<DeviceDisconnectedEvent>? DeviceDisconnected;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceMonitorService"/> class.
    /// </summary>
    public DeviceMonitorService(
        IDeviceWatcher deviceWatcher,
        IDeviceEnumerator deviceEnumerator,
        IDeviceRepository deviceRepository,
        IEventHistoryService eventHistory,
        ILogger<DeviceMonitorService> logger)
    {
        _deviceWatcher = deviceWatcher ?? throw new ArgumentNullException(nameof(deviceWatcher));
        _deviceEnumerator = deviceEnumerator ?? throw new ArgumentNullException(nameof(deviceEnumerator));
        _deviceRepository = deviceRepository ?? throw new ArgumentNullException(nameof(deviceRepository));
        _eventHistory = eventHistory ?? throw new ArgumentNullException(nameof(eventHistory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _devices = new ObservableCollection<UsbDevice>();
        Devices = new ReadOnlyObservableCollection<UsbDevice>(_devices);

        _deviceWatcher.DeviceConnected += OnDeviceConnected;
        _deviceWatcher.DeviceDisconnected += OnDeviceDisconnected;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _logger.LogInformation("Starting device monitor service");

        // Initial enumeration
        await RefreshAsync(cancellationToken);

        // Start watching for changes
        await _deviceWatcher.StartAsync(cancellationToken);

        _logger.LogInformation(
            "Device monitor service started. Found {DeviceCount} devices",
            _devices.Count);
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _logger.LogInformation("Stopping device monitor service");
        await _deviceWatcher.StopAsync(cancellationToken);
        _logger.LogInformation("Device monitor service stopped");
    }

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _logger.LogDebug("Refreshing device list");

        var devices = await _deviceEnumerator.GetConnectedDevicesAsync(cancellationToken);

        lock (_lock)
        {
            _devices.Clear();
            _deviceRepository.Clear();

            foreach (var device in devices)
            {
                _deviceRepository.AddOrUpdate(device);
                _devices.Add(device);
            }
        }

        _logger.LogDebug("Refreshed device list. Count: {DeviceCount}", _devices.Count);
    }

    private void OnDeviceConnected(object? sender, DeviceConnectedEvent e)
    {
        lock (_lock)
        {
            var existing = FindDeviceById(e.DeviceId.Value);
            if (existing is not null)
            {
                existing.MarkConnected();
                _logger.LogDebug(
                    "Existing device reconnected: {DeviceName} ({DeviceId})",
                    e.DeviceName,
                    e.DeviceId);
            }
            else
            {
                _devices.Add(e.Device);
                _deviceRepository.AddOrUpdate(e.Device);
                _logger.LogDebug(
                    "New device connected: {DeviceName} ({DeviceId})",
                    e.DeviceName,
                    e.DeviceId);
            }
        }

        _eventHistory.RecordEvent(e);
        _logger.LogInformation("Device connected: {DeviceName}", e.DeviceName);
        DeviceConnected?.Invoke(this, e);
    }

    private void OnDeviceDisconnected(object? sender, DeviceDisconnectedEvent e)
    {
        lock (_lock)
        {
            var device = FindDeviceById(e.DeviceId.Value);
            if (device is not null)
            {
                device.MarkDisconnected();
                _logger.LogDebug(
                    "Device disconnected: {DeviceName} ({DeviceId})",
                    e.DeviceName,
                    e.DeviceId);
            }
            else
            {
                _logger.LogWarning(
                    "Disconnection event for unknown device: {DeviceId}",
                    e.DeviceId);
            }
        }

        _eventHistory.RecordEvent(e);
        _logger.LogInformation("Device disconnected: {DeviceName}", e.DeviceName);
        DeviceDisconnected?.Invoke(this, e);
    }

    private UsbDevice? FindDeviceById(string deviceId)
    {
        foreach (var device in _devices)
        {
            if (string.Equals(device.Id.Value, deviceId, StringComparison.OrdinalIgnoreCase))
            {
                return device;
            }
        }
        return null;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _deviceWatcher.DeviceConnected -= OnDeviceConnected;
        _deviceWatcher.DeviceDisconnected -= OnDeviceDisconnected;

        await _deviceWatcher.DisposeAsync();

        _logger.LogDebug("Device monitor service disposed");
    }
}
