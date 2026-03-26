using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Infrastructure.DeviceMonitoring;

namespace UsbDeviceMonitor.Infrastructure.Tests.DeviceMonitoring;

/// <summary>
/// Integration tests for WmiDeviceEnumerator.
/// These tests require Windows and interact with actual WMI.
/// </summary>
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
    public async Task GetConnectedDevicesAsync_ReturnsDeviceList()
    {
        // Act
        var devices = await _sut.GetConnectedDevicesAsync();

        // Assert
        devices.Should().NotBeNull();
        // Note: The actual number of devices depends on the test machine
        // Most systems will have at least USB hubs
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetConnectedDevicesAsync_DevicesHaveRequiredProperties()
    {
        // Act
        var devices = await _sut.GetConnectedDevicesAsync();

        // Assert
        foreach (var device in devices)
        {
            device.Id.Value.Should().NotBeNullOrEmpty();
            device.Name.Should().NotBeNullOrEmpty();
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetConnectedDevicesAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var act = () => _sut.GetConnectedDevicesAsync(cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetDeviceByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Arrange
        var invalidId = Core.ValueObjects.DeviceId.From("INVALID\\DEVICE\\ID");

        // Act
        var result = await _sut.GetDeviceByIdAsync(invalidId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetDeviceByIdAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        var deviceId = Core.ValueObjects.DeviceId.From("USB\\TEST\\123");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var act = () => _sut.GetDeviceByIdAsync(deviceId, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task GetConnectedDevicesAsync_CalledMultipleTimes_ReturnsConsistentResults()
    {
        // Act
        var firstCall = await _sut.GetConnectedDevicesAsync();
        var secondCall = await _sut.GetConnectedDevicesAsync();

        // Assert
        // Device counts should be the same (assuming no devices plugged/unplugged during test)
        firstCall.Count.Should().Be(secondCall.Count);
    }
}
