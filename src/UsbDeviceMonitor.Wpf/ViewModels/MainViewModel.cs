using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;
using UsbDeviceMonitor.Application.Services;
using UsbDeviceMonitor.Application.Settings;
using UsbDeviceMonitor.Core.Enums;
using UsbDeviceMonitor.Core.Events;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Wpf.Services;

namespace UsbDeviceMonitor.Wpf.ViewModels;

/// <summary>
/// Main view model for the USB Device Monitor application.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IAsyncDisposable
{
    private readonly IDeviceMonitorService _monitorService;
    private readonly IEventHistoryService _eventHistory;
    private readonly MonitorSettings _settings;
    private readonly IDispatcher _dispatcher;

    /// <summary>
    /// Gets the collection of device view models.
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<DeviceViewModel> _devices = new();

    /// <summary>
    /// Gets the event log entries (most recent first).
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<EventLogEntryViewModel> _eventLog = new();

    /// <summary>
    /// Gets or sets the currently selected device.
    /// </summary>
    [ObservableProperty]
    private DeviceViewModel? _selectedDevice;

    /// <summary>
    /// Gets or sets the filter text for device search.
    /// </summary>
    [ObservableProperty]
    private string _filterText = string.Empty;

    /// <summary>
    /// Gets or sets whether monitoring is active.
    /// </summary>
    [ObservableProperty]
    private bool _isMonitoring;

    /// <summary>
    /// Gets or sets the count of connected devices.
    /// </summary>
    [ObservableProperty]
    private int _connectedCount;

    /// <summary>
    /// Gets or sets the status message.
    /// </summary>
    [ObservableProperty]
    private string _statusMessage = "Ready";

    /// <summary>
    /// Gets or sets whether an operation is in progress.
    /// </summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>
    /// Gets or sets the selected tab index (0 = Recent, 1 = Connected, 2 = Serial Ports).
    /// </summary>
    [ObservableProperty]
    private int _selectedTabIndex = 0;

    /// <summary>
    /// Gets or sets the count of connected serial ports.
    /// </summary>
    [ObservableProperty]
    private int _serialPortCount;

    /// <summary>
    /// Gets the filtered view of devices.
    /// </summary>
    public ICollectionView FilteredDevices { get; }

    /// <summary>
    /// Gets the filtered view of serial port devices.
    /// </summary>
    public ICollectionView SerialPortDevices { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        IDeviceMonitorService monitorService,
        IEventHistoryService eventHistory,
        IOptions<MonitorSettings> settings,
        IDispatcher dispatcher)
    {
        _monitorService = monitorService ?? throw new ArgumentNullException(nameof(monitorService));
        _eventHistory = eventHistory ?? throw new ArgumentNullException(nameof(eventHistory));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

        FilteredDevices = CollectionViewSource.GetDefaultView(Devices);
        FilteredDevices.Filter = FilterDevices;

        // Create a separate view for serial ports
        SerialPortDevices = new CollectionViewSource { Source = Devices }.View;
        SerialPortDevices.Filter = FilterSerialPorts;

        _monitorService.DeviceConnected += OnDeviceConnected;
        _monitorService.DeviceDisconnected += OnDeviceDisconnected;
    }

    partial void OnFilterTextChanged(string value)
    {
        FilteredDevices.Refresh();
        SerialPortDevices.Refresh();
    }

    partial void OnSelectedTabIndexChanged(int value)
    {
        FilteredDevices.Refresh();
        SerialPortDevices.Refresh();
    }

    private bool FilterDevices(object obj)
    {
        if (obj is not DeviceViewModel device)
        {
            return false;
        }

        // Connected tab only shows connected devices
        if (device.Status != DeviceStatus.Connected)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(FilterText))
        {
            return true;
        }

        var searchTerm = FilterText.Trim();

        return device.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
               || (device.ComPort?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false)
               || device.DeviceTypeDisplay.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
               || device.VendorId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
               || device.ProductId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    private bool FilterSerialPorts(object obj)
    {
        if (obj is not DeviceViewModel device)
        {
            return false;
        }

        // Only show connected devices with COM ports
        if (device.Status != DeviceStatus.Connected || !device.HasComPort)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(FilterText))
        {
            return true;
        }

        var searchTerm = FilterText.Trim();

        return device.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
               || (device.ComPort?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false)
               || device.DeviceTypeDisplay.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
               || device.VendorId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
               || device.ProductId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Starts monitoring for USB device changes.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStartMonitoring))]
    private async Task StartMonitoringAsync()
    {
        IsBusy = true;
        StatusMessage = "Starting...";

        try
        {
            await _monitorService.StartAsync();
            await RefreshDeviceListAsync();

            IsMonitoring = true;
            StatusMessage = "Monitoring active";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanStartMonitoring() => !IsMonitoring && !IsBusy;

    /// <summary>
    /// Stops monitoring for USB device changes.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStopMonitoring))]
    private async Task StopMonitoringAsync()
    {
        IsBusy = true;
        StatusMessage = "Stopping...";

        try
        {
            await _monitorService.StopAsync();
            IsMonitoring = false;
            StatusMessage = "Monitoring stopped";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanStopMonitoring() => IsMonitoring && !IsBusy;

    /// <summary>
    /// Refreshes the device list.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        StatusMessage = "Refreshing...";

        try
        {
            await _monitorService.RefreshAsync();
            await RefreshDeviceListAsync();
            StatusMessage = $"Refreshed - {ConnectedCount} devices";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRefresh() => !IsBusy;

    /// <summary>
    /// Copies the selected device's COM port to clipboard.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCopyComPort))]
    private void CopyComPort()
    {
        if (SelectedDevice?.ComPort is not null)
        {
            Clipboard.SetText(SelectedDevice.ComPort);
            StatusMessage = $"Copied {SelectedDevice.ComPort} to clipboard";
        }
    }

    private bool CanCopyComPort() => SelectedDevice?.HasComPort ?? false;

    /// <summary>
    /// Copies all device information to clipboard.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCopyDeviceInfo))]
    private void CopyDeviceInfo()
    {
        if (SelectedDevice is not null)
        {
            Clipboard.SetText(SelectedDevice.GetFullInfoText());
            StatusMessage = $"Copied info for {SelectedDevice.Name}";
        }
    }

    private bool CanCopyDeviceInfo() => SelectedDevice is not null;

    /// <summary>
    /// Exports event history to a file.
    /// </summary>
    [RelayCommand]
    private async Task ExportHistoryAsync()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = ".csv",
            FileName = $"usb-events-{DateTime.Now:yyyy-MM-dd}"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                await _eventHistory.ExportAsync(dialog.FileName);
                StatusMessage = "History exported successfully";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Export failed: {ex.Message}";
            }
        }
    }

    private async Task RefreshDeviceListAsync()
    {
        await _dispatcher.InvokeAsync(() =>
        {
            Devices.Clear();
            foreach (var device in _monitorService.Devices)
            {
                Devices.Add(new DeviceViewModel(device, _settings));
            }
            UpdateConnectedCount();
        });
    }

    private void OnDeviceConnected(object? sender, DeviceConnectedEvent e)
    {
        _dispatcher.Invoke(() =>
        {
            var existing = FindDeviceById(e.DeviceId.Value);
            if (existing is not null)
            {
                existing.UpdateStatus(DeviceStatus.Connected);
                existing.ShowConnectedAnimation(OnIndicatorStateChanged);
            }
            else
            {
                var vm = new DeviceViewModel(e.Device, _settings);
                vm.ShowConnectedAnimation(OnIndicatorStateChanged);
                Devices.Add(vm);
            }

            // Add to event log (most recent first)
            var logEntry = new EventLogEntryViewModel(
                DateTime.Now,
                isConnected: true,
                e.Device.Name,
                e.Device.DeviceType,
                e.Device.ComPort,
                e.Device.VendorProductId.VendorIdHex,
                e.Device.VendorProductId.ProductIdHex,
                e.DeviceId.Value);
            EventLog.Insert(0, logEntry);
            _ = FadeOutHighlightAsync(logEntry);

            UpdateConnectedCount();
            FilteredDevices.Refresh();
            SerialPortDevices.Refresh();
            StatusMessage = $"Connected: {e.DeviceName}";
        });
    }

    private void OnDeviceDisconnected(object? sender, DeviceDisconnectedEvent e)
    {
        _dispatcher.Invoke(() =>
        {
            var device = FindDeviceById(e.DeviceId.Value);
            if (device is not null)
            {
                device.UpdateStatus(DeviceStatus.Disconnected);
                device.ShowDisconnectedAnimation(OnIndicatorStateChanged);

                // Add to event log (most recent first)
                var logEntry = new EventLogEntryViewModel(
                    DateTime.Now,
                    isConnected: false,
                    device.Name,
                    device.DeviceType,
                    device.ComPort,
                    device.VendorId,
                    device.ProductId,
                    e.DeviceId.Value);
                EventLog.Insert(0, logEntry);
                _ = FadeOutHighlightAsync(logEntry);
            }

            UpdateConnectedCount();
            FilteredDevices.Refresh();
            SerialPortDevices.Refresh();
            StatusMessage = $"Disconnected: {e.DeviceName}";
        });
    }

    private async Task FadeOutHighlightAsync(EventLogEntryViewModel entry)
    {
        await Task.Delay(TimeSpan.FromSeconds(_settings.IndicatorDurationSeconds));
        _dispatcher.Invoke(() => entry.IsHighlighted = false);
    }

    private void OnIndicatorStateChanged()
    {
        _dispatcher.Invoke(() =>
        {
            FilteredDevices.Refresh();
            SerialPortDevices.Refresh();
        });
    }

    private DeviceViewModel? FindDeviceById(string deviceId)
    {
        foreach (var device in Devices)
        {
            if (string.Equals(device.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
            {
                return device;
            }
        }
        return null;
    }

    private void UpdateConnectedCount()
    {
        ConnectedCount = Devices.Count(d => d.Status == DeviceStatus.Connected);
        SerialPortCount = Devices.Count(d => d.Status == DeviceStatus.Connected && d.HasComPort);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _monitorService.DeviceConnected -= OnDeviceConnected;
        _monitorService.DeviceDisconnected -= OnDeviceDisconnected;
        await _monitorService.DisposeAsync();
    }
}
