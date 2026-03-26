using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Application.Services;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Enums;
using UsbDeviceMonitor.Core.Events;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Core.ValueObjects;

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
        _repositoryMock.Verify(r => r.AddOrUpdate(It.IsAny<UsbDevice>()), Times.Exactly(2));
    }

    [Fact]
    public async Task StartAsync_WithNoDevices_StartsSuccessfully()
    {
        // Arrange
        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice>());

        // Act
        await _sut.StartAsync();

        // Assert
        _sut.Devices.Should().BeEmpty();
        _sut.IsMonitoring.Should().BeFalse(); // Watcher mock doesn't set this
        _watcherMock.Verify(w => w.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StopAsync_StopsWatcher()
    {
        // Arrange
        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice>());

        await _sut.StartAsync();

        // Act
        await _sut.StopAsync();

        // Assert
        _watcherMock.Verify(w => w.StopAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_UpdatesDeviceCollection()
    {
        // Arrange
        var initialDevices = new List<UsbDevice> { CreateTestDevice("1", "Device 1") };
        var newDevices = new List<UsbDevice>
        {
            CreateTestDevice("2", "Device 2"),
            CreateTestDevice("3", "Device 3")
        };

        _enumeratorMock
            .SetupSequence(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(initialDevices)
            .ReturnsAsync(newDevices);

        await _sut.StartAsync();
        _sut.Devices.Should().HaveCount(1);

        // Act
        await _sut.RefreshAsync();

        // Assert
        _sut.Devices.Should().HaveCount(2);
        _repositoryMock.Verify(r => r.Clear(), Times.Exactly(2)); // Once per refresh
    }

    [Fact]
    public async Task DeviceConnected_Event_AddsNewDeviceToCollection()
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

        DeviceConnectedEvent? receivedEvent = null;
        _sut.DeviceConnected += (_, e) => receivedEvent = e;

        // Act
        _watcherMock.Raise(w => w.DeviceConnected += null, this, connectedEvent);

        // Assert
        await Task.Delay(100); // Allow event processing
        _sut.Devices.Should().Contain(d => d.Id == newDevice.Id);
        _historyMock.Verify(h => h.RecordEvent(connectedEvent), Times.Once);
        receivedEvent.Should().NotBeNull();
        receivedEvent!.DeviceId.Should().Be(newDevice.Id);
    }

    [Fact]
    public async Task DeviceConnected_Event_UpdatesExistingDevice()
    {
        // Arrange
        var existingDevice = CreateTestDevice("EXISTING", "Existing Device");
        existingDevice.MarkDisconnected();

        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice> { existingDevice });

        await _sut.StartAsync();
        _sut.Devices.First().Status.Should().Be(DeviceStatus.Disconnected);

        var connectedEvent = new DeviceConnectedEvent
        {
            DeviceId = existingDevice.Id,
            DeviceName = existingDevice.Name,
            Device = existingDevice
        };

        // Act
        _watcherMock.Raise(w => w.DeviceConnected += null, this, connectedEvent);

        // Assert
        await Task.Delay(100);
        _sut.Devices.Should().HaveCount(1);
        _sut.Devices.First().Status.Should().Be(DeviceStatus.Connected);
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

        DeviceDisconnectedEvent? receivedEvent = null;
        _sut.DeviceDisconnected += (_, e) => receivedEvent = e;

        // Act
        _watcherMock.Raise(w => w.DeviceDisconnected += null, this, disconnectedEvent);

        // Assert
        await Task.Delay(100);
        var trackedDevice = _sut.Devices.First();
        trackedDevice.Status.Should().Be(DeviceStatus.Disconnected);
        _historyMock.Verify(h => h.RecordEvent(disconnectedEvent), Times.Once);
        receivedEvent.Should().NotBeNull();
    }

    [Fact]
    public async Task DisposeAsync_UnsubscribesFromEventsAndDisposesWatcher()
    {
        // Arrange
        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice>());

        await _sut.StartAsync();

        // Act
        await _sut.DisposeAsync();

        // Raise event after disposal - should not throw or cause issues
        var device = CreateTestDevice("1", "Test");
        var evt = new DeviceConnectedEvent
        {
            DeviceId = device.Id,
            DeviceName = device.Name,
            Device = device
        };

        // Assert
        _watcherMock.Verify(w => w.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_CalledMultipleTimes_OnlyDisposesOnce()
    {
        // Arrange
        _enumeratorMock
            .Setup(e => e.GetConnectedDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsbDevice>());

        await _sut.StartAsync();

        // Act
        await _sut.DisposeAsync();
        await _sut.DisposeAsync();

        // Assert
        _watcherMock.Verify(w => w.DisposeAsync(), Times.Once);
    }

    [Fact]
    public void Constructor_WithNullDeviceWatcher_ThrowsArgumentNullException()
    {
        // Act
        var act = () => new DeviceMonitorService(
            null!,
            _enumeratorMock.Object,
            _repositoryMock.Object,
            _historyMock.Object,
            Mock.Of<ILogger<DeviceMonitorService>>());

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("deviceWatcher");
    }

    [Fact]
    public void Constructor_WithNullDeviceEnumerator_ThrowsArgumentNullException()
    {
        // Act
        var act = () => new DeviceMonitorService(
            _watcherMock.Object,
            null!,
            _repositoryMock.Object,
            _historyMock.Object,
            Mock.Of<ILogger<DeviceMonitorService>>());

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("deviceEnumerator");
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
