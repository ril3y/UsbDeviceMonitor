# USB Device Monitor

A lightweight Windows desktop application that monitors USB device connections and disconnections in real-time. Built with WPF and .NET 8, it provides immediate visual feedback with color-coded indicators -- no more digging through Device Manager.

![Connected Devices](docs/screenshots/connected-devices.png)

## Features

- **Real-time USB monitoring** -- detects device connections and disconnections within seconds using WMI
- **Three focused views** -- Recent activity, all Connected devices, and a dedicated Serial Ports tab
- **Serial port tracking** -- see COM port assignments at a glance with prominent port badges
- **Color-coded indicators** -- green for newly connected, red for recently disconnected
- **Search and filter** -- quickly find devices by name
- **Device details** -- view device type, VID/PID, COM port, and timestamps
- **Dark theme** -- easy on the eyes during long sessions
- **Lightweight** -- minimal CPU and memory footprint while running in the background

## Screenshots

### Connected Devices
Shows all currently connected USB devices with type icons, names, and status.

![Connected Devices](docs/screenshots/connected-devices.png)

### Serial Ports
Dedicated view for serial port devices with prominent COM port badges and VID/PID info.

![Serial Ports](docs/screenshots/serial-ports.png)

### Recent Activity
Live event log showing device connection and disconnection events as they happen.

![Main Window](docs/screenshots/main-window.png)

## Getting Started

### Prerequisites

- Windows 10 (1809+) or Windows 11
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Build and Run

```bash
# Clone the repository
git clone https://github.com/YOUR_USERNAME/UsbDeviceMonitor.git
cd UsbDeviceMonitor

# Build
dotnet build

# Run
dotnet run --project src/UsbDeviceMonitor.Wpf
```

### Run Tests

```bash
dotnet test
```

## Architecture

The solution follows **Clean Architecture** with four layers:

```
UsbDeviceMonitor.Wpf          (Presentation - WPF/MVVM)
    |
UsbDeviceMonitor.Application  (Service orchestration)
    |
UsbDeviceMonitor.Infrastructure (WMI, persistence)
    |
UsbDeviceMonitor.Core          (Domain - no dependencies)
```

### Key Design Decisions

- **WMI for device monitoring** -- built into Windows, event-driven (no polling), comprehensive device info
- **MVVM with CommunityToolkit.Mvvm** -- source generators for `[ObservableProperty]` and `[RelayCommand]`
- **Thread-safe** -- `ConcurrentDictionary` for shared state, `SemaphoreSlim` for async coordination
- **Debounced events** -- 500ms delay on insert, 200ms on remove to allow device initialization

### Project Structure

```
src/
  UsbDeviceMonitor.Core/           # Domain entities, value objects, interfaces
  UsbDeviceMonitor.Application/    # Service layer, settings
  UsbDeviceMonitor.Infrastructure/ # WMI watchers, device enumeration, repositories
  UsbDeviceMonitor.Wpf/            # Views, ViewModels, converters, themes
tests/
  UsbDeviceMonitor.Core.Tests/
  UsbDeviceMonitor.Application.Tests/
  UsbDeviceMonitor.Infrastructure.Tests/
```

### Tech Stack

| Component | Technology |
|-----------|-----------|
| UI Framework | WPF (.NET 8) |
| MVVM Toolkit | CommunityToolkit.Mvvm |
| USB Monitoring | WMI (ManagementEventWatcher) |
| Testing | xUnit, Moq, FluentAssertions |
| Installer | WiX Toolset |

## License

This project is provided as-is for personal use.
