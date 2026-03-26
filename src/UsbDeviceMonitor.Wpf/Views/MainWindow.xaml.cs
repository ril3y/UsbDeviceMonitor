using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Wpf.ViewModels;

namespace UsbDeviceMonitor.Wpf.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly IComPortProcessService? _processService;
    private readonly IDeviceControlService? _deviceControlService;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow(MainViewModel viewModel, IComPortProcessService? processService = null, IDeviceControlService? deviceControlService = null)
    {
        InitializeComponent();
        DataContext = viewModel;
        _processService = processService;
        _deviceControlService = deviceControlService;

        SetWindowIcon();

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void SetWindowIcon()
    {
        if (System.Windows.Application.Current.TryFindResource("UsbDeviceIcon") is DrawingImage drawingImage)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawImage(drawingImage, new Rect(0, 0, 32, 32));
            }

            var bitmap = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            Icon = bitmap;
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            // Auto-start monitoring when the window loads
            if (vm.StartMonitoringCommand.CanExecute(null))
            {
                await vm.StartMonitoringCommand.ExecuteAsync(null);
            }
        }
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        if (DataContext is IAsyncDisposable disposable)
        {
            await disposable.DisposeAsync();
        }
    }

    private void DeviceItem_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem item && item.DataContext is DeviceViewModel device)
        {
            var dialog = new DevicePropertiesWindow(device, _processService, _deviceControlService)
            {
                Owner = this
            };
            dialog.ShowDialog();
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        // Direct toggle - no dialog
        Services.ThemeManager.Instance.ToggleTheme();
    }

    private void CopyEventInfo_Click(object sender, RoutedEventArgs e)
    {
        if (EventLogList.SelectedItem is ViewModels.EventLogEntryViewModel entry)
        {
            Clipboard.SetText(entry.GetFullInfoText());
            if (DataContext is ViewModels.MainViewModel vm)
            {
                vm.StatusMessage = $"Copied event info";
            }
        }
    }

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.MainViewModel vm)
        {
            vm.EventLog.Clear();
            vm.StatusMessage = "Event history cleared";
        }
    }

    private async void KillProcessUsingPort_Click(object sender, RoutedEventArgs e)
    {
        if (_processService == null)
        {
            MessageBox.Show(
                "Process service is not available.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        if (SerialPortList.SelectedItem is not DeviceViewModel device || !device.HasComPort)
        {
            MessageBox.Show(
                "Please select a serial port device first.",
                "No Device Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        try
        {
            var processInfo = await _processService.GetProcessUsingPortAsync(device.ComPort!);

            if (processInfo == null)
            {
                MessageBox.Show(
                    $"No process is currently using {device.ComPort}.",
                    "No Process Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Process \"{processInfo.ProcessName}\" (PID: {processInfo.ProcessId}) is using {device.ComPort}.\n\nDo you want to terminate this process?\n\nThis may cause data loss in the application.",
                "Confirm Kill Process",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            var success = await _processService.KillProcessAsync(processInfo.ProcessId);

            if (success)
            {
                MessageBox.Show(
                    $"Process \"{processInfo.ProcessName}\" has been terminated.\nThe COM port should now be available.",
                    "Process Terminated",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                if (DataContext is MainViewModel vm)
                {
                    vm.StatusMessage = $"Terminated process {processInfo.ProcessName} using {device.ComPort}";
                }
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
                $"Error: {ex.Message}\n\nYou may need to run the application as Administrator.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
