using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Enums;

namespace UsbDeviceMonitor.Core.Tests.Entities;

public class UsbDeviceTests
{
    private const string ValidDeviceId = "USB\\VID_0403&PID_6001\\12345";
    private const string ValidDeviceName = "USB Serial Port (COM3)";
    private const string ValidDescription = "FTDI USB Serial Device";
    private const ushort ValidVendorId = 0x0403;
    private const ushort ValidProductId = 0x6001;
    private const string ValidComPort = "COM3";

    [Fact]
    public void Create_WithValidParameters_ReturnsDeviceWithCorrectProperties()
    {
        // Act
        var device = UsbDevice.Create(
            ValidDeviceId,
            ValidDeviceName,
            ValidDescription,
            DeviceType.SerialPort,
            ValidVendorId,
            ValidProductId,
            ValidComPort);

        // Assert
        device.Should().NotBeNull();
        device.Id.Value.Should().Be(ValidDeviceId.ToUpperInvariant());
        device.Name.Should().Be(ValidDeviceName);
        device.Description.Should().Be(ValidDescription);
        device.DeviceType.Should().Be(DeviceType.SerialPort);
        device.ComPort.Should().Be(ValidComPort);
        device.Status.Should().Be(DeviceStatus.Connected);
        device.VendorProductId.VendorId.Should().Be(ValidVendorId);
        device.VendorProductId.ProductId.Should().Be(ValidProductId);
        device.FirstSeenAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        device.LastStatusChange.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Create_WithNullDeviceId_ThrowsArgumentException()
    {
        // Act
        var act = () => UsbDevice.Create(
            null!,
            ValidDeviceName,
            ValidDescription,
            DeviceType.SerialPort,
            ValidVendorId,
            ValidProductId);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithParameterName("deviceInstanceId");
    }

    [Fact]
    public void Create_WithEmptyDeviceId_ThrowsArgumentException()
    {
        // Act
        var act = () => UsbDevice.Create(
            string.Empty,
            ValidDeviceName,
            ValidDescription,
            DeviceType.SerialPort,
            ValidVendorId,
            ValidProductId);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithNullName_ThrowsArgumentException()
    {
        // Act
        var act = () => UsbDevice.Create(
            ValidDeviceId,
            null!,
            ValidDescription,
            DeviceType.SerialPort,
            ValidVendorId,
            ValidProductId);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithParameterName("name");
    }

    [Fact]
    public void Create_WithNullDescription_UsesEmptyString()
    {
        // Act
        var device = UsbDevice.Create(
            ValidDeviceId,
            ValidDeviceName,
            null!,
            DeviceType.SerialPort,
            ValidVendorId,
            ValidProductId);

        // Assert
        device.Description.Should().Be(string.Empty);
    }

    [Fact]
    public void Create_WithNullComPort_HasNullComPort()
    {
        // Act
        var device = UsbDevice.Create(
            ValidDeviceId,
            ValidDeviceName,
            ValidDescription,
            DeviceType.Other,
            ValidVendorId,
            ValidProductId);

        // Assert
        device.ComPort.Should().BeNull();
    }

    [Fact]
    public void MarkDisconnected_WhenConnected_UpdatesStatusAndTimestamp()
    {
        // Arrange
        var device = CreateTestDevice();
        var originalTimestamp = device.LastStatusChange;

        // Small delay to ensure timestamp difference
        Thread.Sleep(10);

        // Act
        device.MarkDisconnected();

        // Assert
        device.Status.Should().Be(DeviceStatus.Disconnected);
        device.LastStatusChange.Should().BeAfter(originalTimestamp);
    }

    [Fact]
    public void MarkDisconnected_WhenAlreadyDisconnected_DoesNotUpdateTimestamp()
    {
        // Arrange
        var device = CreateTestDevice();
        device.MarkDisconnected();
        var timestampAfterFirstDisconnect = device.LastStatusChange;

        Thread.Sleep(10);

        // Act
        device.MarkDisconnected();

        // Assert
        device.Status.Should().Be(DeviceStatus.Disconnected);
        device.LastStatusChange.Should().Be(timestampAfterFirstDisconnect);
    }

    [Fact]
    public void MarkConnected_WhenDisconnected_UpdatesStatusAndTimestamp()
    {
        // Arrange
        var device = CreateTestDevice();
        device.MarkDisconnected();
        var originalTimestamp = device.LastStatusChange;

        Thread.Sleep(10);

        // Act
        device.MarkConnected();

        // Assert
        device.Status.Should().Be(DeviceStatus.Connected);
        device.LastStatusChange.Should().BeAfter(originalTimestamp);
    }

    [Fact]
    public void MarkConnected_WhenAlreadyConnected_DoesNotUpdateTimestamp()
    {
        // Arrange
        var device = CreateTestDevice();
        var originalTimestamp = device.LastStatusChange;

        Thread.Sleep(10);

        // Act
        device.MarkConnected();

        // Assert
        device.Status.Should().Be(DeviceStatus.Connected);
        device.LastStatusChange.Should().Be(originalTimestamp);
    }

    [Fact]
    public void UpdateComPort_UpdatesComPortProperty()
    {
        // Arrange
        var device = CreateTestDevice();

        // Act
        device.UpdateComPort("COM5");

        // Assert
        device.ComPort.Should().Be("COM5");
    }

    [Fact]
    public void UpdateComPort_WithNull_SetsComPortToNull()
    {
        // Arrange
        var device = CreateTestDevice();

        // Act
        device.UpdateComPort(null);

        // Assert
        device.ComPort.Should().BeNull();
    }

    [Fact]
    public void UpdateName_WithValidName_UpdatesName()
    {
        // Arrange
        var device = CreateTestDevice();

        // Act
        device.UpdateName("New Device Name");

        // Assert
        device.Name.Should().Be("New Device Name");
    }

    [Fact]
    public void UpdateName_WithNullOrWhitespace_DoesNotUpdateName()
    {
        // Arrange
        var device = CreateTestDevice();
        var originalName = device.Name;

        // Act
        device.UpdateName(null!);
        device.UpdateName(string.Empty);
        device.UpdateName("   ");

        // Assert
        device.Name.Should().Be(originalName);
    }

    [Fact]
    public void Equals_WithSameDeviceId_ReturnsTrue()
    {
        // Arrange
        var device1 = CreateTestDevice();
        var device2 = CreateTestDevice();

        // Assert
        device1.Equals(device2).Should().BeTrue();
        (device1 == device2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentDeviceId_ReturnsFalse()
    {
        // Arrange
        var device1 = CreateTestDevice();
        var device2 = UsbDevice.Create(
            "USB\\VID_1234&PID_5678\\DIFFERENT",
            "Different Device",
            string.Empty,
            DeviceType.Other,
            0x1234,
            0x5678);

        // Assert
        device1.Equals(device2).Should().BeFalse();
        (device1 != device2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithNull_ReturnsFalse()
    {
        // Arrange
        var device = CreateTestDevice();

        // Assert
        device.Equals(null).Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_WithSameDeviceId_ReturnsSameHashCode()
    {
        // Arrange
        var device1 = CreateTestDevice();
        var device2 = CreateTestDevice();

        // Assert
        device1.GetHashCode().Should().Be(device2.GetHashCode());
    }

    [Fact]
    public void ToString_ReturnsNameAndId()
    {
        // Arrange
        var device = CreateTestDevice();

        // Act
        var result = device.ToString();

        // Assert
        result.Should().Contain(device.Name);
        result.Should().Contain(device.Id.Value);
    }

    private static UsbDevice CreateTestDevice()
    {
        return UsbDevice.Create(
            ValidDeviceId,
            ValidDeviceName,
            ValidDescription,
            DeviceType.SerialPort,
            ValidVendorId,
            ValidProductId,
            ValidComPort);
    }
}
