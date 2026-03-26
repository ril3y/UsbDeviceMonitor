# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build and Run Commands

```bash
# Restore packages
dotnet restore

# Build solution
dotnet build

# Run tests (all projects)
dotnet test

# Run a single test project
dotnet test tests/UsbDeviceMonitor.Core.Tests

# Run a specific test by name
dotnet test --filter "FullyQualifiedName~UsbDeviceTests"

# Run application
dotnet run --project src/UsbDeviceMonitor.Wpf
```

## Architecture Overview

This is a .NET 8 WPF application that monitors USB device connections/disconnections in real-time using WMI (Windows Management Instrumentation). The solution follows Clean Architecture with four layers:

### Layer Dependency Flow
```
UsbDeviceMonitor.Wpf (Presentation)
    ↓
UsbDeviceMonitor.Application (Orchestration)
    ↓
UsbDeviceMonitor.Infrastructure (WMI/Persistence)
    ↓
UsbDeviceMonitor.Core (Domain - no dependencies)
```

### Key Components

**Core Layer** (`UsbDeviceMonitor.Core`): Pure domain logic with no external dependencies
- `UsbDevice` entity with `DeviceId` and `VendorProductId` value objects
- `DeviceStatus` and `DeviceType` enums
- Domain events: `DeviceConnectedEvent`, `DeviceDisconnectedEvent`
- Interfaces: `IDeviceWatcher`, `IDeviceEnumerator`, `IDeviceRepository`

**Application Layer** (`UsbDeviceMonitor.Application`): Service orchestration
- `IDeviceMonitorService` / `DeviceMonitorService` - coordinates device monitoring, maintains device list, raises events
- `MonitorSettings` - configuration (indicator duration, notifications, tray behavior)

**Infrastructure Layer** (`UsbDeviceMonitor.Infrastructure`): Windows-specific implementations
- `WmiDeviceWatcher` - monitors USB events via `ManagementEventWatcher` with WQL queries
- `WmiDeviceEnumerator` - queries `Win32_PnPEntity` and `Win32_SerialPort` for device info
- `InMemoryDeviceRepository` - thread-safe device tracking with `ConcurrentDictionary`
- `EventHistoryService` - maintains event log with configurable max size

**Presentation Layer** (`UsbDeviceMonitor.Wpf`): WPF with MVVM pattern using CommunityToolkit.Mvvm
- `MainViewModel` with `[ObservableProperty]` and `[RelayCommand]` attributes
- `DeviceViewModel` with indicator state animations
- Value converters for status colors and visibility

### Testing Stack
- xUnit for test framework
- Moq for mocking
- FluentAssertions for assertions
- Integration tests marked with `[Trait("Category", "Integration")]`

## Implementation Notes

- All projects enable nullable reference types and treat warnings as errors
- Infrastructure layer targets `net8.0-windows` for WMI access
- WMI queries use debouncing (500ms delay on insert, 200ms on remove) to allow device initialization
- Thread safety: `ConcurrentDictionary` for shared state, `SemaphoreSlim` for async coordination, UI updates via `IDispatcher` abstraction
- Services implement `IAsyncDisposable` and unsubscribe from events during disposal
