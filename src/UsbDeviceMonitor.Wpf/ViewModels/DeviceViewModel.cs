using CommunityToolkit.Mvvm.ComponentModel;
using UsbDeviceMonitor.Application.Settings;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Enums;

namespace UsbDeviceMonitor.Wpf.ViewModels;

/// <summary>
/// Represents the visual state of an indicator.
/// </summary>
public enum IndicatorState
{
    /// <summary>
    /// Normal state - no special highlighting.
    /// </summary>
    Normal,

    /// <summary>
    /// Recently connected - green highlight.
    /// </summary>
    Connected,

    /// <summary>
    /// Recently disconnected - red highlight.
    /// </summary>
    Disconnected
}

/// <summary>
/// View model for displaying a USB device in the UI.
/// </summary>
public sealed partial class DeviceViewModel : ObservableObject
{
    private readonly MonitorSettings _settings;
    private CancellationTokenSource? _animationCts;

    /// <summary>
    /// Gets the unique device identifier.
    /// </summary>
    public string DeviceId { get; }

    /// <summary>
    /// Gets or sets the device name.
    /// </summary>
    [ObservableProperty]
    private string _name;

    /// <summary>
    /// Gets or sets the device description.
    /// </summary>
    [ObservableProperty]
    private string _description;

    /// <summary>
    /// Gets or sets the device type.
    /// </summary>
    [ObservableProperty]
    private DeviceType _deviceType;

    /// <summary>
    /// Gets or sets the COM port for serial devices.
    /// </summary>
    [ObservableProperty]
    private string? _comPort;

    /// <summary>
    /// Gets or sets the connection status.
    /// </summary>
    [ObservableProperty]
    private DeviceStatus _status;

    /// <summary>
    /// Gets or sets the vendor ID as hex string.
    /// </summary>
    [ObservableProperty]
    private string _vendorId;

    /// <summary>
    /// Gets or sets the product ID as hex string.
    /// </summary>
    [ObservableProperty]
    private string _productId;

    /// <summary>
    /// Gets or sets the last status change timestamp.
    /// </summary>
    [ObservableProperty]
    private DateTime _lastStatusChange;

    /// <summary>
    /// Gets or sets the current indicator state for visual feedback.
    /// </summary>
    [ObservableProperty]
    private IndicatorState _indicatorState = IndicatorState.Normal;

    /// <summary>
    /// Gets or sets whether the device row is highlighted.
    /// </summary>
    [ObservableProperty]
    private bool _isHighlighted;

    /// <summary>
    /// Gets a display string for the device type.
    /// </summary>
    public string DeviceTypeDisplay => DeviceType switch
    {
        DeviceType.SerialPort => "Serial Port",
        DeviceType.MassStorage => "Mass Storage",
        DeviceType.HumanInterfaceDevice => "HID",
        DeviceType.Hub => "USB Hub",
        DeviceType.AudioDevice => "Audio",
        DeviceType.VideoDevice => "Video",
        DeviceType.Printer => "Printer",
        DeviceType.NetworkAdapter => "Network",
        DeviceType.Unknown => "Unknown",
        _ => "Other"
    };

    /// <summary>
    /// Gets whether this device has a COM port assigned.
    /// </summary>
    public bool HasComPort => !string.IsNullOrEmpty(ComPort);

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceViewModel"/> class.
    /// </summary>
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

    /// <summary>
    /// Updates the connection status.
    /// </summary>
    public void UpdateStatus(DeviceStatus newStatus)
    {
        Status = newStatus;
        LastStatusChange = DateTime.UtcNow;
        OnPropertyChanged(nameof(HasComPort));
    }

    /// <summary>
    /// Shows the connected animation (green highlight).
    /// </summary>
    public void ShowConnectedAnimation(Action? onStateChanged = null)
    {
        _ = ShowIndicatorAsync(IndicatorState.Connected, onStateChanged);
    }

    /// <summary>
    /// Shows the disconnected animation (red highlight).
    /// </summary>
    public void ShowDisconnectedAnimation(Action? onStateChanged = null)
    {
        _ = ShowIndicatorAsync(IndicatorState.Disconnected, onStateChanged);
    }

    private async Task ShowIndicatorAsync(IndicatorState state, Action? onStateChanged)
    {
        // Cancel any existing animation
        _animationCts?.Cancel();
        _animationCts?.Dispose();
        _animationCts = new CancellationTokenSource();

        var token = _animationCts.Token;

        try
        {
            IndicatorState = state;
            IsHighlighted = true;

            var duration = TimeSpan.FromSeconds(_settings.IndicatorDurationSeconds);
            await Task.Delay(duration, token);

            IndicatorState = IndicatorState.Normal;
            IsHighlighted = false;
            onStateChanged?.Invoke();
        }
        catch (OperationCanceledException)
        {
            // Animation was cancelled - leave state as-is for next animation
        }
    }

    /// <summary>
    /// Updates the view model from an updated domain entity.
    /// </summary>
    public void UpdateFrom(UsbDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        Name = device.Name;
        Description = device.Description;
        ComPort = device.ComPort;
        Status = device.Status;
        LastStatusChange = device.LastStatusChange;
        OnPropertyChanged(nameof(HasComPort));
    }

    /// <summary>
    /// Gets all device information as a formatted string for clipboard.
    /// </summary>
    public string GetFullInfoText()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Name: {Name}");
        sb.AppendLine($"Status: {Status}");
        sb.AppendLine($"Type: {DeviceTypeDisplay}");
        if (HasComPort)
            sb.AppendLine($"COM Port: {ComPort}");
        sb.AppendLine($"Vendor ID: {VendorId}");
        sb.AppendLine($"Product ID: {ProductId}");
        sb.AppendLine($"Device ID: {DeviceId}");
        if (!string.IsNullOrEmpty(Description))
            sb.AppendLine($"Description: {Description}");
        sb.AppendLine($"Last Change: {LastStatusChange:yyyy-MM-dd HH:mm:ss}");
        return sb.ToString().TrimEnd();
    }
}
