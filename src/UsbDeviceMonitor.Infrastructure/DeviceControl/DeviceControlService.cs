using System.Management;
using System.Security.Principal;
using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Core.Interfaces;

namespace UsbDeviceMonitor.Infrastructure.DeviceControl;

/// <summary>
/// Service for controlling USB devices using WMI.
/// </summary>
public sealed class DeviceControlService : IDeviceControlService
{
    private readonly ILogger<DeviceControlService> _logger;

    public DeviceControlService(ILogger<DeviceControlService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool IsRunningAsAdmin
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    public Task<bool> ResetDeviceAsync(string deviceInstanceId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceInstanceId);
        return Task.Run(() => ResetDevice(deviceInstanceId), cancellationToken);
    }

    private bool ResetDevice(string deviceInstanceId)
    {
        if (!IsRunningAsAdmin)
        {
            _logger.LogWarning("Cannot reset device: administrator privileges required");
            return false;
        }

        try
        {
            _logger.LogInformation("Resetting device: {DeviceId}", deviceInstanceId);

            // Escape backslashes for WMI query
            var escapedId = deviceInstanceId.Replace("\\", "\\\\");

            using var searcher = new ManagementObjectSearcher(
                $"SELECT * FROM Win32_PnPEntity WHERE DeviceID = '{escapedId}'");

            using var results = searcher.Get();
            var device = results.Cast<ManagementObject>().FirstOrDefault();

            if (device == null)
            {
                _logger.LogWarning("Device not found: {DeviceId}", deviceInstanceId);
                return false;
            }

            using (device)
            {
                // Disable the device
                _logger.LogDebug("Disabling device...");
                var disableResult = device.InvokeMethod("Disable", null);
                var disableReturnValue = disableResult as int? ?? Convert.ToInt32(disableResult);

                if (disableReturnValue != 0)
                {
                    _logger.LogWarning("Failed to disable device, return code: {ReturnCode}", disableReturnValue);
                    // Continue anyway - try to enable
                }

                // Small delay to ensure the device is fully disabled
                Thread.Sleep(500);

                // Re-enable the device
                _logger.LogDebug("Re-enabling device...");
                var enableResult = device.InvokeMethod("Enable", null);
                var enableReturnValue = enableResult as int? ?? Convert.ToInt32(enableResult);

                if (enableReturnValue != 0)
                {
                    _logger.LogWarning("Failed to enable device, return code: {ReturnCode}", enableReturnValue);
                    return false;
                }

                _logger.LogInformation("Device reset successfully: {DeviceId}", deviceInstanceId);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset device: {DeviceId}", deviceInstanceId);
            return false;
        }
    }
}
