using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Enums;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Infrastructure.DeviceMonitoring;

/// <summary>
/// WMI-based implementation of <see cref="IDeviceEnumerator"/>.
/// </summary>
public sealed partial class WmiDeviceEnumerator : IDeviceEnumerator
{
    private readonly ILogger<WmiDeviceEnumerator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="WmiDeviceEnumerator"/> class.
    /// </summary>
    public WmiDeviceEnumerator(ILogger<WmiDeviceEnumerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<UsbDevice>> GetConnectedDevicesAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => EnumerateDevices(cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<UsbDevice?> GetDeviceByIdAsync(
        DeviceId deviceId,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            try
            {
                var escapedId = deviceId.Value.Replace("\\", "\\\\", StringComparison.Ordinal);
                using var searcher = new ManagementObjectSearcher(
                    $"SELECT * FROM Win32_PnPEntity WHERE DeviceID = '{escapedId}'");

                foreach (ManagementObject obj in searcher.Get())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var device = CreateDeviceFromManagementObject(obj);
                    if (device is not null)
                    {
                        return device;
                    }
                }

                return null;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get device by ID: {DeviceId}", deviceId);
                return null;
            }
        }, cancellationToken);
    }

    private IReadOnlyList<UsbDevice> EnumerateDevices(CancellationToken cancellationToken)
    {
        var devices = new List<UsbDevice>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Query USB devices and serial ports
            EnumerateUsbDevices(devices, seenIds, cancellationToken);
            EnumerateSerialPorts(devices, seenIds, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enumerate USB devices");
        }

        _logger.LogDebug("Enumerated {Count} USB devices", devices.Count);
        return devices.AsReadOnly();
    }

    private void EnumerateUsbDevices(
        List<UsbDevice> devices,
        HashSet<string> seenIds,
        CancellationToken cancellationToken)
    {
        // Query for USB devices (Ports class includes serial ports)
        const string query = @"SELECT * FROM Win32_PnPEntity
                               WHERE (PNPClass = 'Ports' OR PNPClass = 'USB' OR PNPClass = 'USBDevice')
                               AND DeviceID LIKE 'USB%'";

        using var searcher = new ManagementObjectSearcher(query);

        foreach (ManagementObject obj in searcher.Get())
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var device = CreateDeviceFromManagementObject(obj);
                if (device is not null && seenIds.Add(device.Id.Value))
                {
                    devices.Add(device);
                }
            }
            catch (Exception ex)
            {
                var deviceId = obj["DeviceID"]?.ToString() ?? "Unknown";
                _logger.LogWarning(ex, "Failed to parse USB device: {DeviceId}", deviceId);
            }
        }
    }

    private void EnumerateSerialPorts(
        List<UsbDevice> devices,
        HashSet<string> seenIds,
        CancellationToken cancellationToken)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_SerialPort");

            foreach (ManagementObject obj in searcher.Get())
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var device = CreateSerialPortDevice(obj);
                    if (device is not null && seenIds.Add(device.Id.Value))
                    {
                        devices.Add(device);
                    }
                }
                catch (Exception ex)
                {
                    var portName = obj["DeviceID"]?.ToString() ?? "Unknown";
                    _logger.LogWarning(ex, "Failed to parse serial port: {PortName}", portName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enumerate Win32_SerialPort");
        }
    }

    private UsbDevice? CreateDeviceFromManagementObject(ManagementBaseObject obj)
    {
        var deviceId = obj["DeviceID"]?.ToString();
        if (string.IsNullOrEmpty(deviceId))
        {
            return null;
        }

        var name = obj["Name"]?.ToString()
                   ?? obj["Caption"]?.ToString()
                   ?? "Unknown Device";
        var description = obj["Description"]?.ToString() ?? string.Empty;
        var pnpClass = obj["PNPClass"]?.ToString() ?? string.Empty;

        // Get hardware ID for VID/PID extraction
        var hardwareIds = obj["HardwareID"] as string[];
        var hardwareId = hardwareIds?.FirstOrDefault() ?? deviceId;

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

    private UsbDevice? CreateSerialPortDevice(ManagementBaseObject obj)
    {
        var portName = obj["DeviceID"]?.ToString();
        var pnpDeviceId = obj["PNPDeviceID"]?.ToString();

        if (string.IsNullOrEmpty(portName))
        {
            return null;
        }

        // Use PNPDeviceID if available, otherwise generate one
        var deviceId = !string.IsNullOrEmpty(pnpDeviceId)
            ? pnpDeviceId
            : $"SERIALPORT\\{portName}";

        var name = obj["Name"]?.ToString()
                   ?? obj["Caption"]?.ToString()
                   ?? $"Serial Port ({portName})";
        var description = obj["Description"]?.ToString() ?? string.Empty;

        var vidPid = VendorProductId.Parse(pnpDeviceId ?? string.Empty);

        return UsbDevice.Create(
            deviceId,
            name,
            description,
            DeviceType.SerialPort,
            vidPid.VendorId,
            vidPid.ProductId,
            portName);
    }

    private static DeviceType DetermineDeviceType(string pnpClass, string name, string description)
    {
        var combined = $"{pnpClass} {name} {description}".ToLowerInvariant();

        // Check for COM port indicators
        if (ComPortPattern().IsMatch(combined) || combined.Contains("serial"))
        {
            return DeviceType.SerialPort;
        }

        return combined switch
        {
            var s when s.Contains("mass storage") || s.Contains("disk drive") => DeviceType.MassStorage,
            var s when s.Contains("hid") || s.Contains("human interface") => DeviceType.HumanInterfaceDevice,
            var s when s.Contains("keyboard") => DeviceType.HumanInterfaceDevice,
            var s when s.Contains("mouse") => DeviceType.HumanInterfaceDevice,
            var s when s.Contains("hub") => DeviceType.Hub,
            var s when s.Contains("audio") || s.Contains("sound") => DeviceType.AudioDevice,
            var s when s.Contains("video") || s.Contains("camera") || s.Contains("webcam") => DeviceType.VideoDevice,
            var s when s.Contains("printer") || s.Contains("scanner") => DeviceType.Printer,
            var s when s.Contains("network") || s.Contains("ethernet") || s.Contains("wifi") => DeviceType.NetworkAdapter,
            _ => DeviceType.Other
        };
    }

    private static string? ExtractComPort(string name)
    {
        var match = ComPortExtractPattern().Match(name);
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex(@"com\d+", RegexOptions.IgnoreCase)]
    private static partial Regex ComPortPattern();

    [GeneratedRegex(@"\((COM\d+)\)", RegexOptions.IgnoreCase)]
    private static partial Regex ComPortExtractPattern();
}
