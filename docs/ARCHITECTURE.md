# USB Device Monitor - Technical Architecture

## 1. Solution Structure

```
UsbDeviceMonitor.sln
│
├── src/
│   ├── UsbDeviceMonitor.Core/           # .NET 8 Class Library
│   ├── UsbDeviceMonitor.Application/    # .NET 8 Class Library
│   ├── UsbDeviceMonitor.Infrastructure/ # .NET 8 Class Library (Windows)
│   └── UsbDeviceMonitor.Wpf/            # .NET 8 WPF Application
│
└── tests/
    ├── UsbDeviceMonitor.Core.Tests/
    ├── UsbDeviceMonitor.Application.Tests/
    └── UsbDeviceMonitor.Infrastructure.Tests/
```

## 2. Package Dependencies

### Core (no external dependencies)
- None (pure domain logic)

### Application
- Microsoft.Extensions.DependencyInjection.Abstractions
- Microsoft.Extensions.Logging.Abstractions

### Infrastructure
- System.Management (WMI)
- Microsoft.Extensions.Hosting
- Microsoft.Extensions.Options

### WPF
- CommunityToolkit.Mvvm (MVVM framework)
- Microsoft.Extensions.Hosting
- Hardcodet.NotifyIcon.Wpf (system tray)

### Tests
- xUnit
- Moq
- FluentAssertions
- Microsoft.NET.Test.Sdk

---

## 3. Core Layer - Domain Model

### 3.1 Entities

```csharp
// File: src/UsbDeviceMonitor.Core/Entities/UsbDevice.cs

namespace UsbDeviceMonitor.Core.Entities;

/// <summary>
/// Represents a USB device with its identifying information and current state.
/// </summary>
public sealed class UsbDevice : IEquatable<UsbDevice>
{
    public DeviceId Id { get; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DeviceType DeviceType { get; }
    public VendorProductId VendorProductId { get; }
    public string? ComPort { get; private set; }
    public DeviceStatus Status { get; private set; }
    public DateTime LastStatusChange { get; private set; }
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

    public void MarkConnected()
    {
        if (Status == DeviceStatus.Connected)
            return;

        Status = DeviceStatus.Connected;
        LastStatusChange = DateTime.UtcNow;
    }

    public void MarkDisconnected()
    {
        if (Status == DeviceStatus.Disconnected)
            return;

        Status = DeviceStatus.Disconnected;
        LastStatusChange = DateTime.UtcNow;
    }

    public void UpdateComPort(string? comPort)
    {
        ComPort = comPort;
    }

    public void UpdateName(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;
    }

    public bool Equals(UsbDevice? other) => other is not null && Id == other.Id;
    public override bool Equals(object? obj) => Equals(obj as UsbDevice);
    public override int GetHashCode() => Id.GetHashCode();
    public override string ToString() => $"{Name} ({Id})";
}
```

### 3.2 Value Objects

```csharp
// File: src/UsbDeviceMonitor.Core/ValueObjects/DeviceId.cs

namespace UsbDeviceMonitor.Core.ValueObjects;

/// <summary>
/// Strongly-typed identifier for a USB device based on its instance ID.
/// </summary>
public readonly record struct DeviceId
{
    public string Value { get; }

    private DeviceId(string value)
    {
        Value = value;
    }

    public static DeviceId From(string deviceInstanceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceInstanceId);
        return new DeviceId(deviceInstanceId.ToUpperInvariant());
    }

    public override string ToString() => Value;

    public static implicit operator string(DeviceId id) => id.Value;
}
```

```csharp
// File: src/UsbDeviceMonitor.Core/ValueObjects/VendorProductId.cs

namespace UsbDeviceMonitor.Core.ValueObjects;

/// <summary>
/// Represents the USB Vendor ID (VID) and Product ID (PID) combination.
/// </summary>
public readonly record struct VendorProductId
{
    public ushort VendorId { get; }
    public ushort ProductId { get; }

    public string VendorIdHex => $"0x{VendorId:X4}";
    public string ProductIdHex => $"0x{ProductId:X4}";

    private VendorProductId(ushort vendorId, ushort productId)
    {
        VendorId = vendorId;
        ProductId = productId;
    }

    public static VendorProductId Create(ushort vendorId, ushort productId)
    {
        return new VendorProductId(vendorId, productId);
    }

    public static VendorProductId Parse(string hardwareId)
    {
        // Parse from strings like "USB\VID_0403&PID_6001"
        var vid = ExtractId(hardwareId, "VID_");
        var pid = ExtractId(hardwareId, "PID_");
        return new VendorProductId(vid, pid);
    }

    private static ushort ExtractId(string source, string prefix)
    {
        var startIndex = source.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (startIndex < 0) return 0;

        startIndex += prefix.Length;
        var endIndex = startIndex;

        while (endIndex < source.Length &&
               Uri.IsHexDigit(source[endIndex]))
        {
            endIndex++;
        }

        var hexValue = source[startIndex..endIndex];
        return Convert.ToUInt16(hexValue, 16);
    }

    public override string ToString() => $"VID:{VendorIdHex} PID:{ProductIdHex}";
}
```

### 3.3 Enumerations

```csharp
// File: src/UsbDeviceMonitor.Core/Enums/DeviceStatus.cs

namespace UsbDeviceMonitor.Core.Enums;

public enum DeviceStatus
{
    Unknown = 0,
    Connected = 1,
    Disconnected = 2
}
```

```csharp
// File: src/UsbDeviceMonitor.Core/Enums/DeviceType.cs

namespace UsbDeviceMonitor.Core.Enums;

public enum DeviceType
{
    Unknown = 0,
    SerialPort = 1,
    MassStorage = 2,
    HumanInterfaceDevice = 3,
    Hub = 4,
    AudioDevice = 5,
    VideoDevice = 6,
    Printer = 7,
    Other = 99
}
```

### 3.4 Domain Events

```csharp
// File: src/UsbDeviceMonitor.Core/Events/DeviceEventBase.cs

namespace UsbDeviceMonitor.Core.Events;

public abstract record DeviceEventBase
{
    public DeviceId DeviceId { get; init; }
    public string DeviceName { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public sealed record DeviceConnectedEvent : DeviceEventBase
{
    public required UsbDevice Device { get; init; }
}

public sealed record DeviceDisconnectedEvent : DeviceEventBase
{
    public required UsbDevice Device { get; init; }
}

public sealed record DeviceUpdatedEvent : DeviceEventBase
{
    public required UsbDevice Device { get; init; }
    public string? PreviousComPort { get; init; }
}
```

### 3.5 Core Interfaces

```csharp
// File: src/UsbDeviceMonitor.Core/Interfaces/IDeviceWatcher.cs

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Monitors USB device connections and disconnections.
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
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops monitoring for device changes.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets whether the watcher is currently monitoring.
    /// </summary>
    bool IsMonitoring { get; }
}
```

```csharp
// File: src/UsbDeviceMonitor.Core/Interfaces/IDeviceEnumerator.cs

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Enumerates connected USB devices.
/// </summary>
public interface IDeviceEnumerator
{
    /// <summary>
    /// Gets all currently connected USB devices.
    /// </summary>
    Task<IReadOnlyList<UsbDevice>> GetConnectedDevicesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific device by its ID.
    /// </summary>
    Task<UsbDevice?> GetDeviceByIdAsync(
        DeviceId deviceId,
        CancellationToken cancellationToken = default);
}
```

```csharp
// File: src/UsbDeviceMonitor.Core/Interfaces/IDeviceRepository.cs

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Repository for tracking known devices and their history.
/// </summary>
public interface IDeviceRepository
{
    IReadOnlyCollection<UsbDevice> GetAllDevices();
    UsbDevice? GetById(DeviceId id);
    void AddOrUpdate(UsbDevice device);
    void Remove(DeviceId id);
    void Clear();
}
```

```csharp
// File: src/UsbDeviceMonitor.Core/Interfaces/IEventHistoryService.cs

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Manages the history of device events.
/// </summary>
public interface IEventHistoryService
{
    IReadOnlyList<DeviceEventBase> GetRecentEvents(int count = 100);
    void RecordEvent(DeviceEventBase deviceEvent);
    void Clear();
    Task ExportAsync(string filePath, CancellationToken cancellationToken = default);
}
```

---

## 4. Application Layer

### 4.1 Services

```csharp
// File: src/UsbDeviceMonitor.Application/Services/IDeviceMonitorService.cs

namespace UsbDeviceMonitor.Application.Services;

/// <summary>
/// Orchestrates device monitoring, maintaining the device list and raising events.
/// </summary>
public interface IDeviceMonitorService : IAsyncDisposable
{
    /// <summary>
    /// Observable collection of all known devices.
    /// </summary>
    IReadOnlyObservableCollection<UsbDevice> Devices { get; }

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
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops monitoring.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forces a refresh of the device list.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets whether monitoring is active.
    /// </summary>
    bool IsMonitoring { get; }
}
```

```csharp
// File: src/UsbDeviceMonitor.Application/Services/DeviceMonitorService.cs

namespace UsbDeviceMonitor.Application.Services;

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

    public IReadOnlyObservableCollection<UsbDevice> Devices { get; }
    public bool IsMonitoring => _deviceWatcher.IsMonitoring;

    public event EventHandler<DeviceConnectedEvent>? DeviceConnected;
    public event EventHandler<DeviceDisconnectedEvent>? DeviceDisconnected;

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

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting device monitor service");

        // Initial enumeration
        await RefreshAsync(cancellationToken);

        // Start watching for changes
        await _deviceWatcher.StartAsync(cancellationToken);

        _logger.LogInformation("Device monitor service started. Found {DeviceCount} devices", _devices.Count);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Stopping device monitor service");
        await _deviceWatcher.StopAsync(cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var devices = await _deviceEnumerator.GetConnectedDevicesAsync(cancellationToken);

        lock (_lock)
        {
            _devices.Clear();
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
            var existing = _devices.FirstOrDefault(d => d.Id == e.DeviceId);
            if (existing is not null)
            {
                existing.MarkConnected();
            }
            else
            {
                _devices.Add(e.Device);
            }

            _deviceRepository.AddOrUpdate(e.Device);
        }

        _eventHistory.RecordEvent(e);
        _logger.LogInformation("Device connected: {DeviceName}", e.DeviceName);
        DeviceConnected?.Invoke(this, e);
    }

    private void OnDeviceDisconnected(object? sender, DeviceDisconnectedEvent e)
    {
        lock (_lock)
        {
            var device = _devices.FirstOrDefault(d => d.Id == e.DeviceId);
            if (device is not null)
            {
                device.MarkDisconnected();
            }
        }

        _eventHistory.RecordEvent(e);
        _logger.LogInformation("Device disconnected: {DeviceName}", e.DeviceName);
        DeviceDisconnected?.Invoke(this, e);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        _deviceWatcher.DeviceConnected -= OnDeviceConnected;
        _deviceWatcher.DeviceDisconnected -= OnDeviceDisconnected;

        await _deviceWatcher.DisposeAsync();
    }
}
```

### 4.2 Settings

```csharp
// File: src/UsbDeviceMonitor.Application/Settings/MonitorSettings.cs

namespace UsbDeviceMonitor.Application.Settings;

public sealed class MonitorSettings
{
    public const string SectionName = "Monitor";

    /// <summary>
    /// Duration in seconds to show the connection/disconnection indicator.
    /// </summary>
    public int IndicatorDurationSeconds { get; set; } = 5;

    /// <summary>
    /// Whether to show system tray notifications.
    /// </summary>
    public bool ShowNotifications { get; set; } = true;

    /// <summary>
    /// Whether to minimize to system tray instead of taskbar.
    /// </summary>
    public bool MinimizeToTray { get; set; } = true;

    /// <summary>
    /// Whether to start the application with Windows.
    /// </summary>
    public bool StartWithWindows { get; set; } = false;

    /// <summary>
    /// Maximum number of events to keep in history.
    /// </summary>
    public int MaxHistoryEvents { get; set; } = 100;

    /// <summary>
    /// Device types to monitor (empty = all).
    /// </summary>
    public List<DeviceType> FilteredDeviceTypes { get; set; } = new();
}
```

---

## 5. Infrastructure Layer

### 5.1 WMI Device Watcher

```csharp
// File: src/UsbDeviceMonitor.Infrastructure/DeviceMonitoring/WmiDeviceWatcher.cs

namespace UsbDeviceMonitor.Infrastructure.DeviceMonitoring;

/// <summary>
/// WMI-based implementation of IDeviceWatcher.
/// Uses Win32_DeviceChangeEvent for real-time monitoring.
/// </summary>
public sealed class WmiDeviceWatcher : IDeviceWatcher
{
    private readonly IDeviceEnumerator _deviceEnumerator;
    private readonly ILogger<WmiDeviceWatcher> _logger;
    private ManagementEventWatcher? _insertWatcher;
    private ManagementEventWatcher? _removeWatcher;
    private readonly HashSet<DeviceId> _knownDevices = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private bool _isMonitoring;
    private bool _disposed;

    public event EventHandler<DeviceConnectedEvent>? DeviceConnected;
    public event EventHandler<DeviceDisconnectedEvent>? DeviceDisconnected;
    public bool IsMonitoring => _isMonitoring;

    public WmiDeviceWatcher(
        IDeviceEnumerator deviceEnumerator,
        ILogger<WmiDeviceWatcher> logger)
    {
        _deviceEnumerator = deviceEnumerator ?? throw new ArgumentNullException(nameof(deviceEnumerator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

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
            foreach (var device in currentDevices)
            {
                _knownDevices.Add(device.Id);
            }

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
        finally
        {
            _semaphore.Release();
        }
    }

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
        try
        {
            // Small delay to allow device to fully initialize
            Task.Delay(500).ContinueWith(async _ =>
            {
                var devices = await _deviceEnumerator.GetConnectedDevicesAsync();
                foreach (var device in devices)
                {
                    if (_knownDevices.Add(device.Id))
                    {
                        _logger.LogDebug("Device inserted: {DeviceId}", device.Id);
                        DeviceConnected?.Invoke(this, new DeviceConnectedEvent
                        {
                            DeviceId = device.Id,
                            DeviceName = device.Name,
                            Device = device
                        });
                    }
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing device insertion event");
        }
    }

    private void OnDeviceRemoved(object sender, EventArrivedEventArgs e)
    {
        try
        {
            Task.Delay(200).ContinueWith(async _ =>
            {
                var currentDevices = await _deviceEnumerator.GetConnectedDevicesAsync();
                var currentIds = currentDevices.Select(d => d.Id).ToHashSet();

                var removedIds = _knownDevices.Where(id => !currentIds.Contains(id)).ToList();
                foreach (var removedId in removedIds)
                {
                    _knownDevices.Remove(removedId);

                    // Create a placeholder device for the event
                    var device = UsbDevice.Create(
                        removedId.Value,
                        "Unknown Device",
                        string.Empty,
                        DeviceType.Unknown,
                        0, 0);
                    device.MarkDisconnected();

                    _logger.LogDebug("Device removed: {DeviceId}", removedId);
                    DeviceDisconnected?.Invoke(this, new DeviceDisconnectedEvent
                    {
                        DeviceId = removedId,
                        DeviceName = device.Name,
                        Device = device
                    });
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing device removal event");
        }
    }

    private void StopWatchers()
    {
        if (_insertWatcher is not null)
        {
            _insertWatcher.EventArrived -= OnDeviceInserted;
            _insertWatcher.Stop();
            _insertWatcher.Dispose();
            _insertWatcher = null;
        }

        if (_removeWatcher is not null)
        {
            _removeWatcher.EventArrived -= OnDeviceRemoved;
            _removeWatcher.Stop();
            _removeWatcher.Dispose();
            _removeWatcher = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        await StopAsync();
        _semaphore.Dispose();
    }
}
```

### 5.2 WMI Device Enumerator

```csharp
// File: src/UsbDeviceMonitor.Infrastructure/DeviceMonitoring/WmiDeviceEnumerator.cs

namespace UsbDeviceMonitor.Infrastructure.DeviceMonitoring;

/// <summary>
/// WMI-based implementation of IDeviceEnumerator.
/// </summary>
public sealed class WmiDeviceEnumerator : IDeviceEnumerator
{
    private readonly ILogger<WmiDeviceEnumerator> _logger;

    public WmiDeviceEnumerator(ILogger<WmiDeviceEnumerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<IReadOnlyList<UsbDevice>> GetConnectedDevicesAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var devices = new List<UsbDevice>();

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PnPEntity WHERE PNPClass = 'Ports' OR PNPClass = 'USB'");

                foreach (var obj in searcher.Get())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var device = CreateDeviceFromManagementObject(obj);
                        if (device is not null)
                        {
                            devices.Add(device);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to parse device: {DeviceId}",
                            obj["DeviceID"]);
                    }
                }

                // Also get serial ports specifically
                var serialPorts = GetSerialPortDevices(cancellationToken);
                foreach (var serialDevice in serialPorts)
                {
                    if (!devices.Any(d => d.Id == serialDevice.Id))
                    {
                        devices.Add(serialDevice);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enumerate USB devices");
            }

            return (IReadOnlyList<UsbDevice>)devices.AsReadOnly();
        }, cancellationToken);
    }

    public Task<UsbDevice?> GetDeviceByIdAsync(
        DeviceId deviceId,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            try
            {
                var escapedId = deviceId.Value.Replace("\\", "\\\\");
                using var searcher = new ManagementObjectSearcher(
                    $"SELECT * FROM Win32_PnPEntity WHERE DeviceID = '{escapedId}'");

                var obj = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
                return obj is not null ? CreateDeviceFromManagementObject(obj) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get device by ID: {DeviceId}", deviceId);
                return null;
            }
        }, cancellationToken);
    }

    private UsbDevice? CreateDeviceFromManagementObject(ManagementBaseObject obj)
    {
        var deviceId = obj["DeviceID"]?.ToString();
        if (string.IsNullOrEmpty(deviceId))
            return null;

        var name = obj["Name"]?.ToString() ?? obj["Caption"]?.ToString() ?? "Unknown Device";
        var description = obj["Description"]?.ToString() ?? string.Empty;
        var hardwareId = (obj["HardwareID"] as string[])?.FirstOrDefault() ?? string.Empty;
        var pnpClass = obj["PNPClass"]?.ToString() ?? string.Empty;

        var vidPid = VendorProductId.Parse(hardwareId);
        var deviceType = DetermineDeviceType(pnpClass, name, description);
        var comPort = ExtractComPort(name);

        return UsbDevice.Create(
            deviceId,
            name,
            description,
            deviceType,
            vidPid.VendorId,
            vidPid.ProductId,
            comPort);
    }

    private IEnumerable<UsbDevice> GetSerialPortDevices(CancellationToken cancellationToken)
    {
        var devices = new List<UsbDevice>();

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_SerialPort");

            foreach (var obj in searcher.Get())
            {
                cancellationToken.ThrowIfCancellationRequested();

                var deviceId = obj["DeviceID"]?.ToString();
                var name = obj["Name"]?.ToString() ?? obj["Caption"]?.ToString() ?? "Serial Port";
                var description = obj["Description"]?.ToString() ?? string.Empty;
                var pnpDeviceId = obj["PNPDeviceID"]?.ToString() ?? deviceId ?? Guid.NewGuid().ToString();

                var vidPid = VendorProductId.Parse(pnpDeviceId);

                devices.Add(UsbDevice.Create(
                    pnpDeviceId,
                    name,
                    description,
                    DeviceType.SerialPort,
                    vidPid.VendorId,
                    vidPid.ProductId,
                    deviceId));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enumerate serial ports");
        }

        return devices;
    }

    private static DeviceType DetermineDeviceType(string pnpClass, string name, string description)
    {
        var combined = $"{pnpClass} {name} {description}".ToLowerInvariant();

        return combined switch
        {
            _ when combined.Contains("com") && combined.Contains("port") => DeviceType.SerialPort,
            _ when combined.Contains("serial") => DeviceType.SerialPort,
            _ when combined.Contains("mass storage") => DeviceType.MassStorage,
            _ when combined.Contains("disk") => DeviceType.MassStorage,
            _ when combined.Contains("hid") => DeviceType.HumanInterfaceDevice,
            _ when combined.Contains("keyboard") => DeviceType.HumanInterfaceDevice,
            _ when combined.Contains("mouse") => DeviceType.HumanInterfaceDevice,
            _ when combined.Contains("hub") => DeviceType.Hub,
            _ when combined.Contains("audio") => DeviceType.AudioDevice,
            _ when combined.Contains("video") => DeviceType.VideoDevice,
            _ when combined.Contains("camera") => DeviceType.VideoDevice,
            _ when combined.Contains("printer") => DeviceType.Printer,
            _ => DeviceType.Other
        };
    }

    private static string? ExtractComPort(string name)
    {
        // Extract COM port from strings like "USB Serial Port (COM3)"
        var match = System.Text.RegularExpressions.Regex.Match(
            name,
            @"\(COM\d+\)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        if (match.Success)
        {
            return match.Value.Trim('(', ')');
        }

        return null;
    }
}
```

### 5.3 In-Memory Device Repository

```csharp
// File: src/UsbDeviceMonitor.Infrastructure/Persistence/InMemoryDeviceRepository.cs

namespace UsbDeviceMonitor.Infrastructure.Persistence;

/// <summary>
/// Thread-safe in-memory implementation of IDeviceRepository.
/// </summary>
public sealed class InMemoryDeviceRepository : IDeviceRepository
{
    private readonly ConcurrentDictionary<DeviceId, UsbDevice> _devices = new();

    public IReadOnlyCollection<UsbDevice> GetAllDevices()
    {
        return _devices.Values.ToList().AsReadOnly();
    }

    public UsbDevice? GetById(DeviceId id)
    {
        return _devices.TryGetValue(id, out var device) ? device : null;
    }

    public void AddOrUpdate(UsbDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _devices.AddOrUpdate(device.Id, device, (_, _) => device);
    }

    public void Remove(DeviceId id)
    {
        _devices.TryRemove(id, out _);
    }

    public void Clear()
    {
        _devices.Clear();
    }
}
```

### 5.4 Event History Service

```csharp
// File: src/UsbDeviceMonitor.Infrastructure/Services/EventHistoryService.cs

namespace UsbDeviceMonitor.Infrastructure.Services;

public sealed class EventHistoryService : IEventHistoryService
{
    private readonly IOptions<MonitorSettings> _settings;
    private readonly ConcurrentQueue<DeviceEventBase> _events = new();
    private readonly object _trimLock = new();

    public EventHistoryService(IOptions<MonitorSettings> settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public IReadOnlyList<DeviceEventBase> GetRecentEvents(int count = 100)
    {
        return _events.TakeLast(Math.Min(count, _settings.Value.MaxHistoryEvents)).ToList();
    }

    public void RecordEvent(DeviceEventBase deviceEvent)
    {
        ArgumentNullException.ThrowIfNull(deviceEvent);
        _events.Enqueue(deviceEvent);
        TrimIfNeeded();
    }

    public void Clear()
    {
        _events.Clear();
    }

    public async Task ExportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var events = _events.ToList();
        var lines = new List<string>
        {
            "Timestamp,Event Type,Device ID,Device Name"
        };

        foreach (var evt in events)
        {
            var eventType = evt switch
            {
                DeviceConnectedEvent => "Connected",
                DeviceDisconnectedEvent => "Disconnected",
                _ => "Unknown"
            };

            lines.Add($"{evt.Timestamp:O},{eventType},{evt.DeviceId},{evt.DeviceName}");
        }

        await File.WriteAllLinesAsync(filePath, lines, cancellationToken);
    }

    private void TrimIfNeeded()
    {
        var maxEvents = _settings.Value.MaxHistoryEvents;
        if (_events.Count <= maxEvents)
            return;

        lock (_trimLock)
        {
            while (_events.Count > maxEvents && _events.TryDequeue(out _))
            {
                // Dequeue excess events
            }
        }
    }
}
```

---

## 6. Presentation Layer (WPF)

### 6.1 ViewModels

```csharp
// File: src/UsbDeviceMonitor.Wpf/ViewModels/MainViewModel.cs

namespace UsbDeviceMonitor.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject, IAsyncDisposable
{
    private readonly IDeviceMonitorService _monitorService;
    private readonly IEventHistoryService _eventHistory;
    private readonly IOptions<MonitorSettings> _settings;
    private readonly IDispatcher _dispatcher;

    [ObservableProperty]
    private ObservableCollection<DeviceViewModel> _devices = new();

    [ObservableProperty]
    private DeviceViewModel? _selectedDevice;

    [ObservableProperty]
    private string _filterText = string.Empty;

    [ObservableProperty]
    private bool _isMonitoring;

    [ObservableProperty]
    private int _connectedCount;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    public ICollectionView FilteredDevices { get; }

    public MainViewModel(
        IDeviceMonitorService monitorService,
        IEventHistoryService eventHistory,
        IOptions<MonitorSettings> settings,
        IDispatcher dispatcher)
    {
        _monitorService = monitorService ?? throw new ArgumentNullException(nameof(monitorService));
        _eventHistory = eventHistory ?? throw new ArgumentNullException(nameof(eventHistory));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

        FilteredDevices = CollectionViewSource.GetDefaultView(Devices);
        FilteredDevices.Filter = FilterDevices;

        _monitorService.DeviceConnected += OnDeviceConnected;
        _monitorService.DeviceDisconnected += OnDeviceDisconnected;
    }

    partial void OnFilterTextChanged(string value)
    {
        FilteredDevices.Refresh();
    }

    private bool FilterDevices(object obj)
    {
        if (obj is not DeviceViewModel device)
            return false;

        if (string.IsNullOrWhiteSpace(FilterText))
            return true;

        return device.Name.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
               (device.ComPort?.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ?? false) ||
               device.DeviceType.ToString().Contains(FilterText, StringComparison.OrdinalIgnoreCase);
    }

    [RelayCommand]
    private async Task StartMonitoringAsync()
    {
        try
        {
            StatusMessage = "Starting...";
            await _monitorService.StartAsync();

            await _dispatcher.InvokeAsync(() =>
            {
                Devices.Clear();
                foreach (var device in _monitorService.Devices)
                {
                    Devices.Add(new DeviceViewModel(device, _settings.Value));
                }
                UpdateConnectedCount();
            });

            IsMonitoring = true;
            StatusMessage = "Monitoring active";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task StopMonitoringAsync()
    {
        await _monitorService.StopAsync();
        IsMonitoring = false;
        StatusMessage = "Monitoring stopped";
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        StatusMessage = "Refreshing...";
        await _monitorService.RefreshAsync();

        await _dispatcher.InvokeAsync(() =>
        {
            Devices.Clear();
            foreach (var device in _monitorService.Devices)
            {
                Devices.Add(new DeviceViewModel(device, _settings.Value));
            }
            UpdateConnectedCount();
        });

        StatusMessage = "Refreshed";
    }

    [RelayCommand]
    private void CopyComPort()
    {
        if (SelectedDevice?.ComPort is not null)
        {
            Clipboard.SetText(SelectedDevice.ComPort);
            StatusMessage = $"Copied {SelectedDevice.ComPort}";
        }
    }

    private void OnDeviceConnected(object? sender, DeviceConnectedEvent e)
    {
        _dispatcher.Invoke(() =>
        {
            var existing = Devices.FirstOrDefault(d => d.DeviceId == e.DeviceId.Value);
            if (existing is not null)
            {
                existing.UpdateStatus(DeviceStatus.Connected);
            }
            else
            {
                var vm = new DeviceViewModel(e.Device, _settings.Value);
                vm.ShowConnectedAnimation();
                Devices.Add(vm);
            }
            UpdateConnectedCount();
            StatusMessage = $"Connected: {e.DeviceName}";
        });
    }

    private void OnDeviceDisconnected(object? sender, DeviceDisconnectedEvent e)
    {
        _dispatcher.Invoke(() =>
        {
            var device = Devices.FirstOrDefault(d => d.DeviceId == e.DeviceId.Value);
            if (device is not null)
            {
                device.UpdateStatus(DeviceStatus.Disconnected);
                device.ShowDisconnectedAnimation();
            }
            UpdateConnectedCount();
            StatusMessage = $"Disconnected: {e.DeviceName}";
        });
    }

    private void UpdateConnectedCount()
    {
        ConnectedCount = Devices.Count(d => d.Status == DeviceStatus.Connected);
    }

    public async ValueTask DisposeAsync()
    {
        _monitorService.DeviceConnected -= OnDeviceConnected;
        _monitorService.DeviceDisconnected -= OnDeviceDisconnected;
        await _monitorService.DisposeAsync();
    }
}
```

```csharp
// File: src/UsbDeviceMonitor.Wpf/ViewModels/DeviceViewModel.cs

namespace UsbDeviceMonitor.Wpf.ViewModels;

public partial class DeviceViewModel : ObservableObject
{
    private readonly MonitorSettings _settings;
    private CancellationTokenSource? _animationCts;

    public string DeviceId { get; }

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string _description;

    [ObservableProperty]
    private DeviceType _deviceType;

    [ObservableProperty]
    private string? _comPort;

    [ObservableProperty]
    private DeviceStatus _status;

    [ObservableProperty]
    private string _vendorId;

    [ObservableProperty]
    private string _productId;

    [ObservableProperty]
    private DateTime _lastStatusChange;

    [ObservableProperty]
    private IndicatorState _indicatorState = IndicatorState.Normal;

    [ObservableProperty]
    private bool _isHighlighted;

    public DeviceViewModel(UsbDevice device, MonitorSettings settings)
    {
        ArgumentNullException.ThrowIfNull(device);
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        DeviceId = device.Id.Value;
        _name = device.Name;
        _description = device.Description;
        _deviceType = device.DeviceType;
        _comPort = device.ComPort;
        _status = device.Status;
        _vendorId = device.VendorProductId.VendorIdHex;
        _productId = device.VendorProductId.ProductIdHex;
        _lastStatusChange = device.LastStatusChange;
    }

    public void UpdateStatus(DeviceStatus newStatus)
    {
        Status = newStatus;
        LastStatusChange = DateTime.UtcNow;
    }

    public async void ShowConnectedAnimation()
    {
        await ShowIndicatorAsync(IndicatorState.Connected);
    }

    public async void ShowDisconnectedAnimation()
    {
        await ShowIndicatorAsync(IndicatorState.Disconnected);
    }

    private async Task ShowIndicatorAsync(IndicatorState state)
    {
        // Cancel any existing animation
        _animationCts?.Cancel();
        _animationCts = new CancellationTokenSource();

        try
        {
            IndicatorState = state;
            IsHighlighted = true;

            await Task.Delay(
                TimeSpan.FromSeconds(_settings.IndicatorDurationSeconds),
                _animationCts.Token);

            IndicatorState = IndicatorState.Normal;
            IsHighlighted = false;
        }
        catch (OperationCanceledException)
        {
            // Animation was cancelled, that's fine
        }
    }
}

public enum IndicatorState
{
    Normal,
    Connected,
    Disconnected
}
```

### 6.2 Views (XAML)

```xml
<!-- File: src/UsbDeviceMonitor.Wpf/Views/MainWindow.xaml -->

<Window x:Class="UsbDeviceMonitor.Wpf.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:vm="clr-namespace:UsbDeviceMonitor.Wpf.ViewModels"
        xmlns:converters="clr-namespace:UsbDeviceMonitor.Wpf.Converters"
        mc:Ignorable="d"
        Title="USB Device Monitor"
        Height="600" Width="800"
        MinHeight="400" MinWidth="500"
        WindowStartupLocation="CenterScreen"
        d:DataContext="{d:DesignInstance Type=vm:MainViewModel}">

    <Window.Resources>
        <converters:DeviceStatusToColorConverter x:Key="StatusToColorConverter"/>
        <converters:IndicatorStateToColorConverter x:Key="IndicatorToColorConverter"/>
        <converters:BoolToVisibilityConverter x:Key="BoolToVisibility"/>

        <!-- Device Item Template -->
        <DataTemplate x:Key="DeviceItemTemplate" DataType="{x:Type vm:DeviceViewModel}">
            <Border Padding="12,10"
                    BorderThickness="0,0,0,1"
                    BorderBrush="#E0E0E0"
                    Background="{Binding IsHighlighted, Converter={StaticResource BoolToVisibility},
                                ConverterParameter=Highlight}">
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="Auto"/>
                        <ColumnDefinition Width="*"/>
                        <ColumnDefinition Width="Auto"/>
                    </Grid.ColumnDefinitions>

                    <!-- Status Indicator -->
                    <Ellipse Grid.Column="0"
                             Width="12" Height="12"
                             Margin="0,0,12,0"
                             VerticalAlignment="Center"
                             Fill="{Binding IndicatorState, Converter={StaticResource IndicatorToColorConverter}}"/>

                    <!-- Device Info -->
                    <StackPanel Grid.Column="1" VerticalAlignment="Center">
                        <TextBlock Text="{Binding Name}"
                                   FontWeight="SemiBold"
                                   FontSize="14"/>
                        <StackPanel Orientation="Horizontal" Margin="0,4,0,0">
                            <TextBlock Text="{Binding DeviceType}"
                                       Foreground="#666666"
                                       FontSize="12"/>
                            <TextBlock Text=" | "
                                       Foreground="#999999"
                                       FontSize="12"
                                       Visibility="{Binding ComPort, Converter={StaticResource BoolToVisibility}}"/>
                            <TextBlock Text="{Binding ComPort}"
                                       Foreground="#0066CC"
                                       FontSize="12"
                                       FontWeight="Medium"
                                       Visibility="{Binding ComPort, Converter={StaticResource BoolToVisibility}}"/>
                            <TextBlock Text=" | VID:"
                                       Foreground="#999999"
                                       FontSize="12"/>
                            <TextBlock Text="{Binding VendorId}"
                                       Foreground="#666666"
                                       FontSize="12"/>
                            <TextBlock Text=" PID:"
                                       Foreground="#999999"
                                       FontSize="12"/>
                            <TextBlock Text="{Binding ProductId}"
                                       Foreground="#666666"
                                       FontSize="12"/>
                        </StackPanel>
                    </StackPanel>

                    <!-- Status Badge -->
                    <Border Grid.Column="2"
                            Padding="8,4"
                            CornerRadius="4"
                            Background="{Binding Status, Converter={StaticResource StatusToColorConverter}}"
                            VerticalAlignment="Center">
                        <TextBlock Text="{Binding Status}"
                                   Foreground="White"
                                   FontSize="11"
                                   FontWeight="Medium"/>
                    </Border>
                </Grid>
            </Border>
        </DataTemplate>
    </Window.Resources>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>

        <!-- Toolbar -->
        <Border Grid.Row="0"
                Background="#F5F5F5"
                BorderThickness="0,0,0,1"
                BorderBrush="#E0E0E0"
                Padding="16,12">
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="Auto"/>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="Auto"/>
                </Grid.ColumnDefinitions>

                <!-- Action Buttons -->
                <StackPanel Grid.Column="0" Orientation="Horizontal">
                    <Button Content="Start"
                            Command="{Binding StartMonitoringCommand}"
                            IsEnabled="{Binding IsMonitoring, Converter={StaticResource InverseBool}}"
                            Padding="16,8"
                            Margin="0,0,8,0"/>
                    <Button Content="Stop"
                            Command="{Binding StopMonitoringCommand}"
                            IsEnabled="{Binding IsMonitoring}"
                            Padding="16,8"
                            Margin="0,0,8,0"/>
                    <Button Content="Refresh"
                            Command="{Binding RefreshCommand}"
                            Padding="16,8"/>
                </StackPanel>

                <!-- Search Box -->
                <TextBox Grid.Column="2"
                         Text="{Binding FilterText, UpdateSourceTrigger=PropertyChanged}"
                         Width="200"
                         Padding="8,6"
                         VerticalContentAlignment="Center">
                    <TextBox.Style>
                        <Style TargetType="TextBox">
                            <Style.Triggers>
                                <Trigger Property="Text" Value="">
                                    <Setter Property="Background">
                                        <Setter.Value>
                                            <VisualBrush Stretch="None" AlignmentX="Left">
                                                <VisualBrush.Visual>
                                                    <TextBlock Text="Filter devices..."
                                                               Foreground="#999999"
                                                               Margin="8,0,0,0"/>
                                                </VisualBrush.Visual>
                                            </VisualBrush>
                                        </Setter.Value>
                                    </Setter>
                                </Trigger>
                            </Style.Triggers>
                        </Style>
                    </TextBox.Style>
                </TextBox>
            </Grid>
        </Border>

        <!-- Device List -->
        <ListBox Grid.Row="1"
                 ItemsSource="{Binding FilteredDevices}"
                 SelectedItem="{Binding SelectedDevice}"
                 ItemTemplate="{StaticResource DeviceItemTemplate}"
                 BorderThickness="0"
                 ScrollViewer.HorizontalScrollBarVisibility="Disabled"
                 VirtualizingPanel.IsVirtualizing="True"
                 VirtualizingPanel.VirtualizationMode="Recycling">
            <ListBox.ItemContainerStyle>
                <Style TargetType="ListBoxItem">
                    <Setter Property="HorizontalContentAlignment" Value="Stretch"/>
                    <Setter Property="Padding" Value="0"/>
                    <Setter Property="Margin" Value="0"/>
                </Style>
            </ListBox.ItemContainerStyle>
        </ListBox>

        <!-- Status Bar -->
        <Border Grid.Row="2"
                Background="#F5F5F5"
                BorderThickness="0,1,0,0"
                BorderBrush="#E0E0E0"
                Padding="16,8">
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="Auto"/>
                </Grid.ColumnDefinitions>

                <TextBlock Grid.Column="0"
                           Text="{Binding StatusMessage}"
                           VerticalAlignment="Center"/>

                <StackPanel Grid.Column="1" Orientation="Horizontal">
                    <TextBlock Text="Connected: "
                               Foreground="#666666"
                               VerticalAlignment="Center"/>
                    <TextBlock Text="{Binding ConnectedCount}"
                               FontWeight="SemiBold"
                               VerticalAlignment="Center"/>
                    <Ellipse Width="8" Height="8"
                             Margin="12,0,4,0"
                             Fill="{Binding IsMonitoring, Converter={StaticResource BoolToVisibility},
                                    ConverterParameter=StatusIndicator}"/>
                    <TextBlock Text="{Binding IsMonitoring, Converter={StaticResource BoolToVisibility},
                                      ConverterParameter=StatusText}"
                               FontSize="12"
                               VerticalAlignment="Center"/>
                </StackPanel>
            </Grid>
        </Border>
    </Grid>
</Window>
```

### 6.3 Value Converters

```csharp
// File: src/UsbDeviceMonitor.Wpf/Converters/IndicatorStateToColorConverter.cs

namespace UsbDeviceMonitor.Wpf.Converters;

public sealed class IndicatorStateToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush ConnectedBrush = new(Color.FromRgb(76, 175, 80));   // Green
    private static readonly SolidColorBrush DisconnectedBrush = new(Color.FromRgb(244, 67, 54)); // Red
    private static readonly SolidColorBrush NormalBrush = new(Color.FromRgb(158, 158, 158));     // Gray

    static IndicatorStateToColorConverter()
    {
        ConnectedBrush.Freeze();
        DisconnectedBrush.Freeze();
        NormalBrush.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            IndicatorState.Connected => ConnectedBrush,
            IndicatorState.Disconnected => DisconnectedBrush,
            _ => NormalBrush
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

```csharp
// File: src/UsbDeviceMonitor.Wpf/Converters/DeviceStatusToColorConverter.cs

namespace UsbDeviceMonitor.Wpf.Converters;

public sealed class DeviceStatusToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush ConnectedBrush = new(Color.FromRgb(76, 175, 80));
    private static readonly SolidColorBrush DisconnectedBrush = new(Color.FromRgb(158, 158, 158));
    private static readonly SolidColorBrush UnknownBrush = new(Color.FromRgb(255, 193, 7));

    static DeviceStatusToColorConverter()
    {
        ConnectedBrush.Freeze();
        DisconnectedBrush.Freeze();
        UnknownBrush.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            DeviceStatus.Connected => ConnectedBrush,
            DeviceStatus.Disconnected => DisconnectedBrush,
            _ => UnknownBrush
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

---

## 7. Dependency Injection Setup

```csharp
// File: src/UsbDeviceMonitor.Wpf/App.xaml.cs

namespace UsbDeviceMonitor.Wpf;

public partial class App : Application
{
    private readonly IHost _host;

    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, config) =>
            {
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: true);
                config.AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true);
            })
            .ConfigureServices((context, services) =>
            {
                // Configuration
                services.Configure<MonitorSettings>(
                    context.Configuration.GetSection(MonitorSettings.SectionName));

                // Core services
                services.AddSingleton<IDeviceRepository, InMemoryDeviceRepository>();
                services.AddSingleton<IEventHistoryService, EventHistoryService>();

                // Infrastructure services
                services.AddSingleton<IDeviceEnumerator, WmiDeviceEnumerator>();
                services.AddSingleton<IDeviceWatcher, WmiDeviceWatcher>();

                // Application services
                services.AddSingleton<IDeviceMonitorService, DeviceMonitorService>();

                // WPF services
                services.AddSingleton<IDispatcher, WpfDispatcher>();

                // ViewModels
                services.AddTransient<MainViewModel>();
                services.AddTransient<HistoryViewModel>();
                services.AddTransient<SettingsViewModel>();

                // Views
                services.AddTransient<MainWindow>();
            })
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddDebug();
                logging.SetMinimumLevel(LogLevel.Debug);
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();
        base.OnExit(e);
    }
}
```

---

## 8. Testing Strategy

### 8.1 Unit Test Examples

```csharp
// File: tests/UsbDeviceMonitor.Core.Tests/Entities/UsbDeviceTests.cs

namespace UsbDeviceMonitor.Core.Tests.Entities;

public class UsbDeviceTests
{
    [Fact]
    public void Create_WithValidParameters_ReturnsDevice()
    {
        // Arrange
        var deviceId = "USB\\VID_0403&PID_6001\\12345";
        var name = "USB Serial Port (COM3)";
        var description = "FTDI USB Serial Device";

        // Act
        var device = UsbDevice.Create(
            deviceId, name, description,
            DeviceType.SerialPort, 0x0403, 0x6001, "COM3");

        // Assert
        device.Should().NotBeNull();
        device.Name.Should().Be(name);
        device.Status.Should().Be(DeviceStatus.Connected);
        device.ComPort.Should().Be("COM3");
        device.VendorProductId.VendorId.Should().Be(0x0403);
    }

    [Fact]
    public void Create_WithNullDeviceId_ThrowsArgumentException()
    {
        // Act
        var act = () => UsbDevice.Create(
            null!, "Name", "Description",
            DeviceType.Other, 0, 0);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void MarkDisconnected_WhenConnected_UpdatesStatus()
    {
        // Arrange
        var device = CreateTestDevice();

        // Act
        device.MarkDisconnected();

        // Assert
        device.Status.Should().Be(DeviceStatus.Disconnected);
        device.LastStatusChange.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void MarkConnected_WhenAlreadyConnected_DoesNotUpdateTimestamp()
    {
        // Arrange
        var device = CreateTestDevice();
        var originalTimestamp = device.LastStatusChange;

        // Act
        Thread.Sleep(10);
        device.MarkConnected();

        // Assert
        device.LastStatusChange.Should().Be(originalTimestamp);
    }

    private static UsbDevice CreateTestDevice()
    {
        return UsbDevice.Create(
            "USB\\TEST\\001",
            "Test Device",
            "Test Description",
            DeviceType.Other,
            0x1234,
            0x5678);
    }
}
```

```csharp
// File: tests/UsbDeviceMonitor.Application.Tests/Services/DeviceMonitorServiceTests.cs

namespace UsbDeviceMonitor.Application.Tests.Services;

public class DeviceMonitorServiceTests
{
    private readonly Mock<IDeviceWatcher> _watcherMock;
    private readonly Mock<IDeviceEnumerator> _enumeratorMock;
    private readonly Mock<IDeviceRepository> _repositoryMock;
    private readonly Mock<IEventHistoryService> _historyMock;
    private readonly DeviceMonitorService _sut;

    public DeviceMonitorServiceTests()
    {
        _watcherMock = new Mock<IDeviceWatcher>();
        _enumeratorMock = new Mock<IDeviceEnumerator>();
        _repositoryMock = new Mock<IDeviceRepository>();
        _historyMock = new Mock<IEventHistoryService>();

        _sut = new DeviceMonitorService(
            _watcherMock.Object,
            _enumeratorMock.Object,
            _repositoryMock.Object,
            _historyMock.Object,
            Mock.Of<ILogger<DeviceMonitorService>>());
    }

    [Fact]
    public async Task StartAsync_EnumeratesDevicesAndStartsWatcher()
    {
        // Arrange
        var devices = new List<UsbDevice>
        {
            CreateTestDevice("1", "Device 1"),
            CreateTestDevice("2", "Device 2")
        };

        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(devices);

        // Act
        await _sut.StartAsync();

        // Assert
        _sut.Devices.Should().HaveCount(2);
        _watcherMock.Verify(w => w.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeviceConnected_Event_AddsDeviceToCollection()
    {
        // Arrange
        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice>());

        await _sut.StartAsync();

        var newDevice = CreateTestDevice("NEW", "New Device");
        var connectedEvent = new DeviceConnectedEvent
        {
            DeviceId = newDevice.Id,
            DeviceName = newDevice.Name,
            Device = newDevice
        };

        // Act
        _watcherMock.Raise(w => w.DeviceConnected += null, this, connectedEvent);

        // Assert
        await Task.Delay(100); // Allow event processing
        _sut.Devices.Should().Contain(d => d.Id == newDevice.Id);
        _historyMock.Verify(h => h.RecordEvent(connectedEvent), Times.Once);
    }

    [Fact]
    public async Task DeviceDisconnected_Event_UpdatesDeviceStatus()
    {
        // Arrange
        var device = CreateTestDevice("1", "Test Device");
        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice> { device });

        await _sut.StartAsync();

        var disconnectedEvent = new DeviceDisconnectedEvent
        {
            DeviceId = device.Id,
            DeviceName = device.Name,
            Device = device
        };

        // Act
        _watcherMock.Raise(w => w.DeviceDisconnected += null, this, disconnectedEvent);

        // Assert
        await Task.Delay(100);
        var trackedDevice = _sut.Devices.FirstOrDefault(d => d.Id == device.Id);
        trackedDevice.Should().NotBeNull();
        trackedDevice!.Status.Should().Be(DeviceStatus.Disconnected);
    }

    private static UsbDevice CreateTestDevice(string id, string name)
    {
        return UsbDevice.Create(
            $"USB\\TEST\\{id}",
            name,
            "Test Description",
            DeviceType.Other,
            0x1234,
            0x5678);
    }
}
```

### 8.2 Integration Test Example

```csharp
// File: tests/UsbDeviceMonitor.Infrastructure.Tests/DeviceMonitoring/WmiDeviceEnumeratorTests.cs

namespace UsbDeviceMonitor.Infrastructure.Tests.DeviceMonitoring;

[Collection("WMI Tests")]
public class WmiDeviceEnumeratorTests
{
    private readonly WmiDeviceEnumerator _sut;

    public WmiDeviceEnumeratorTests()
    {
        _sut = new WmiDeviceEnumerator(Mock.Of<ILogger<WmiDeviceEnumerator>>());
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetConnectedDevicesAsync_ReturnsDevices()
    {
        // Act
        var devices = await _sut.GetConnectedDevicesAsync();

        // Assert
        devices.Should().NotBeNull();
        // At minimum, most systems have USB hubs
        // Note: This test may vary based on the test machine
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetConnectedDevicesAsync_WithCancellation_ThrowsOperationCanceled()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var act = () => _sut.GetConnectedDevicesAsync(cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
```

---

## 9. Key Implementation Patterns

### 9.1 Thread Safety
- Use `ConcurrentDictionary` for shared state
- UI updates via `IDispatcher` abstraction
- `SemaphoreSlim` for async coordination

### 9.2 Disposal Pattern
- Implement `IAsyncDisposable` for services
- Unsubscribe from events in disposal
- Use `using` declarations where appropriate

### 9.3 Error Handling
- Catch and log WMI exceptions
- Graceful degradation when devices can't be enumerated
- User-friendly error messages in UI

### 9.4 Performance
- Virtualized ListBox for device list
- Debounce rapid device events
- Async operations for WMI queries

---

## 10. Build and Run

```bash
# Restore packages
dotnet restore

# Build solution
dotnet build

# Run tests
dotnet test

# Run application
dotnet run --project src/UsbDeviceMonitor.Wpf
```
