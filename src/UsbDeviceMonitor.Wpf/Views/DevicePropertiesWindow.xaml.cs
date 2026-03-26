using System.Windows;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Core.ValueObjects;
using UsbDeviceMonitor.Wpf.ViewModels;

namespace UsbDeviceMonitor.Wpf.Views;

public partial class DevicePropertiesWindow : Window
{
    private readonly DeviceViewModel _device;
    private readonly IComPortProcessService? _processService;
    private readonly IDeviceControlService? _deviceControlService;
    private ProcessInfo? _currentProcessInfo;

    public DevicePropertiesWindow(DeviceViewModel device, IComPortProcessService? processService = null, IDeviceControlService? deviceControlService = null)
    {
        InitializeComponent();
        _device = device;
        _processService = processService;
        _deviceControlService = deviceControlService;
        PopulateFields();

        if (_device.HasComPort && _processService != null)
        {
            _ = LoadProcessInfoAsync();
        }
    }

    private void PopulateFields()
    {
        DeviceNameText.Text = _device.Name;
        DeviceStatusText.Text = _device.Status.ToString();
        DeviceStatusText.Foreground = _device.Status == Core.Enums.DeviceStatus.Connected
            ? System.Windows.Media.Brushes.Green
            : System.Windows.Media.Brushes.Red;

        DeviceTypeText.Text = _device.DeviceTypeDisplay;
        VendorIdText.Text = _device.VendorId;
        ProductIdText.Text = _device.ProductId;
        DeviceIdText.Text = _device.DeviceId;
        LastChangeText.Text = _device.LastStatusChange.ToString("yyyy-MM-dd HH:mm:ss");

        if (_device.HasComPort)
        {
            ComPortText.Text = _device.ComPort;
            ComPortPanel.Visibility = Visibility.Visible;

            // Show process info section for serial ports when service is available
            if (_processService != null)
            {
                ProcessInfoSection.Visibility = Visibility.Visible;
            }

            // Show reset button if device control service is available
            if (_deviceControlService != null)
            {
                ResetPortButton.Visibility = Visibility.Visible;
                if (!_deviceControlService.IsRunningAsAdmin)
                {
                    ResetPortButton.ToolTip = "Requires Administrator privileges";
                }
            }
        }
        else
        {
            ComPortPanel.Visibility = Visibility.Collapsed;
        }

        if (!string.IsNullOrWhiteSpace(_device.Description) && _device.Description != _device.Name)
        {
            DescriptionText.Text = _device.Description;
            DescriptionPanel.Visibility = Visibility.Visible;
        }
        else
        {
            DescriptionPanel.Visibility = Visibility.Collapsed;
        }
    }

    private async Task LoadProcessInfoAsync()
    {
        if (_processService == null || string.IsNullOrEmpty(_device.ComPort))
            return;

        try
        {
            ProcessLoadingPanel.Visibility = Visibility.Visible;
            NoProcessText.Visibility = Visibility.Collapsed;
            ProcessDetailsPanel.Visibility = Visibility.Collapsed;

            _currentProcessInfo = await _processService.GetProcessUsingPortAsync(_device.ComPort);

            ProcessLoadingPanel.Visibility = Visibility.Collapsed;

            if (_currentProcessInfo == null)
            {
                NoProcessText.Visibility = Visibility.Visible;
            }
            else
            {
                DisplayProcessInfo(_currentProcessInfo);
                ProcessDetailsPanel.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            ProcessLoadingPanel.Visibility = Visibility.Collapsed;
            NoProcessText.Text = $"Error loading process info: {ex.Message}";
            NoProcessText.Visibility = Visibility.Visible;
        }
    }

    private void DisplayProcessInfo(ProcessInfo info)
    {
        ProcessNameText.Text = info.ProcessName;
        ProcessIdText.Text = info.ProcessId.ToString();

        if (!string.IsNullOrEmpty(info.ExecutablePath))
        {
            ProcessPathText.Text = info.ExecutablePath;
            ProcessPathPanel.Visibility = Visibility.Visible;
        }
        else
        {
            ProcessPathPanel.Visibility = Visibility.Collapsed;
        }

        if (!string.IsNullOrEmpty(info.CommandLine))
        {
            ProcessCmdLineText.Text = info.CommandLine;
            ProcessCmdLinePanel.Visibility = Visibility.Visible;
        }
        else
        {
            ProcessCmdLinePanel.Visibility = Visibility.Collapsed;
        }

        if (!string.IsNullOrEmpty(info.UserName))
        {
            ProcessUserText.Text = info.UserName;
            ProcessUserPanel.Visibility = Visibility.Visible;
        }
        else
        {
            ProcessUserPanel.Visibility = Visibility.Collapsed;
        }
    }

    private async void KillProcess_Click(object sender, RoutedEventArgs e)
    {
        if (_processService == null || _currentProcessInfo == null)
            return;

        var result = MessageBox.Show(
            $"Are you sure you want to terminate process \"{_currentProcessInfo.ProcessName}\" (PID: {_currentProcessInfo.ProcessId})?\n\nThis may cause data loss in the application.",
            "Confirm Kill Process",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            KillProcessButton.IsEnabled = false;
            KillProcessButton.Content = "Killing...";

            var success = await _processService.KillProcessAsync(_currentProcessInfo.ProcessId);

            if (success)
            {
                MessageBox.Show(
                    $"Process \"{_currentProcessInfo.ProcessName}\" has been terminated.\nThe COM port should now be available.",
                    "Process Terminated",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // Refresh the process info
                await LoadProcessInfoAsync();
            }
            else
            {
                MessageBox.Show(
                    "Failed to terminate the process. You may need to run the application as Administrator.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error terminating process: {ex.Message}\n\nYou may need to run the application as Administrator.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            KillProcessButton.IsEnabled = true;
            KillProcessButton.Content = "Kill Process";
        }
    }

    private async void ResetPort_Click(object sender, RoutedEventArgs e)
    {
        if (_deviceControlService == null)
            return;

        if (!_deviceControlService.IsRunningAsAdmin)
        {
            MessageBox.Show(
                "Resetting a device requires Administrator privileges.\n\nPlease restart the application as Administrator.",
                "Administrator Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var result = MessageBox.Show(
            $"This will reset the USB device, releasing {_device.ComPort} from any application using it.\n\nThe device will briefly disconnect and reconnect.\n\nContinue?",
            "Confirm Reset Device",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            ResetPortButton.IsEnabled = false;
            ResetPortButton.Content = "Resetting...";

            var success = await _deviceControlService.ResetDeviceAsync(_device.DeviceId);

            if (success)
            {
                MessageBox.Show(
                    $"Device has been reset.\n{_device.ComPort} should now be available.",
                    "Device Reset",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // Refresh the process info after a short delay
                await Task.Delay(1000);
                await LoadProcessInfoAsync();
            }
            else
            {
                MessageBox.Show(
                    "Failed to reset the device.\n\nThe device may not support this operation, or you may need Administrator privileges.",
                    "Reset Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error resetting device: {ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            ResetPortButton.IsEnabled = true;
            ResetPortButton.Content = "Reset Port";
        }
    }

    private void CopyInfo_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(_device.GetFullInfoText());
        MessageBox.Show("Device info copied to clipboard.", "Copied", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
