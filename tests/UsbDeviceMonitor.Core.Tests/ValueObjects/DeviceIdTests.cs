using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Tests.ValueObjects;

public class DeviceIdTests
{
    [Fact]
    public void From_WithValidId_ReturnsDeviceId()
    {
        // Arrange
        var deviceInstanceId = "USB\\VID_0403&PID_6001\\12345";

        // Act
        var deviceId = DeviceId.From(deviceInstanceId);

        // Assert
        deviceId.Value.Should().Be(deviceInstanceId.ToUpperInvariant());
    }

    [Fact]
    public void From_NormalizesToUppercase()
    {
        // Arrange
        var deviceInstanceId = "usb\\vid_0403&pid_6001\\12345";

        // Act
        var deviceId = DeviceId.From(deviceInstanceId);

        // Assert
        deviceId.Value.Should().Be("USB\\VID_0403&PID_6001\\12345");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void From_WithNullOrEmptyString_ThrowsArgumentException(string? input)
    {
        // Act
        var act = () => DeviceId.From(input!);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ToString_ReturnsValue()
    {
        // Arrange
        var deviceInstanceId = "USB\\VID_0403&PID_6001\\12345";
        var deviceId = DeviceId.From(deviceInstanceId);

        // Act
        var result = deviceId.ToString();

        // Assert
        result.Should().Be(deviceInstanceId.ToUpperInvariant());
    }

    [Fact]
    public void ImplicitConversionToString_ReturnsValue()
    {
        // Arrange
        var deviceInstanceId = "USB\\VID_0403&PID_6001\\12345";
        var deviceId = DeviceId.From(deviceInstanceId);

        // Act
        string result = deviceId;

        // Assert
        result.Should().Be(deviceInstanceId.ToUpperInvariant());
    }

    [Fact]
    public void Equality_WithSameValue_ReturnsTrue()
    {
        // Arrange
        var deviceId1 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var deviceId2 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");

        // Assert
        deviceId1.Should().Be(deviceId2);
        (deviceId1 == deviceId2).Should().BeTrue();
    }

    [Fact]
    public void Equality_WithDifferentCase_ReturnsTrue()
    {
        // Arrange - IDs are normalized to uppercase
        var deviceId1 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var deviceId2 = DeviceId.From("usb\\vid_0403&pid_6001\\12345");

        // Assert
        deviceId1.Should().Be(deviceId2);
    }

    [Fact]
    public void Equality_WithDifferentValue_ReturnsFalse()
    {
        // Arrange
        var deviceId1 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var deviceId2 = DeviceId.From("USB\\VID_1234&PID_5678\\ABCDE");

        // Assert
        deviceId1.Should().NotBe(deviceId2);
        (deviceId1 != deviceId2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameValue_ReturnsSameHash()
    {
        // Arrange
        var deviceId1 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var deviceId2 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");

        // Assert
        deviceId1.GetHashCode().Should().Be(deviceId2.GetHashCode());
    }

    [Fact]
    public void CanBeUsedAsHashSetKey()
    {
        // Arrange
        var deviceId1 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var deviceId2 = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var deviceId3 = DeviceId.From("USB\\VID_1234&PID_5678\\ABCDE");

        var hashSet = new HashSet<DeviceId> { deviceId1 };

        // Act & Assert
        hashSet.Contains(deviceId2).Should().BeTrue();
        hashSet.Contains(deviceId3).Should().BeFalse();
        hashSet.Add(deviceId2).Should().BeFalse(); // Already exists
        hashSet.Add(deviceId3).Should().BeTrue();
        hashSet.Should().HaveCount(2);
    }

    [Fact]
    public void CanBeUsedAsDictionaryKey()
    {
        // Arrange
        var deviceId = DeviceId.From("USB\\VID_0403&PID_6001\\12345");
        var dictionary = new Dictionary<DeviceId, string>
        {
            { deviceId, "Test Device" }
        };

        // Act
        var lookupId = DeviceId.From("usb\\vid_0403&pid_6001\\12345"); // Different case

        // Assert
        dictionary.ContainsKey(lookupId).Should().BeTrue();
        dictionary[lookupId].Should().Be("Test Device");
    }
}
