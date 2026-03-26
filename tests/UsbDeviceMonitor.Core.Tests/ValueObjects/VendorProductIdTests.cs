using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Tests.ValueObjects;

public class VendorProductIdTests
{
    [Fact]
    public void Create_WithValidIds_ReturnsCorrectValues()
    {
        // Act
        var vidPid = VendorProductId.Create(0x0403, 0x6001);

        // Assert
        vidPid.VendorId.Should().Be(0x0403);
        vidPid.ProductId.Should().Be(0x6001);
    }

    [Fact]
    public void VendorIdHex_ReturnsFormattedHexString()
    {
        // Arrange
        var vidPid = VendorProductId.Create(0x0403, 0x6001);

        // Assert
        vidPid.VendorIdHex.Should().Be("0x0403");
    }

    [Fact]
    public void ProductIdHex_ReturnsFormattedHexString()
    {
        // Arrange
        var vidPid = VendorProductId.Create(0x0403, 0x6001);

        // Assert
        vidPid.ProductIdHex.Should().Be("0x6001");
    }

    [Theory]
    [InlineData("USB\\VID_0403&PID_6001\\12345", 0x0403, 0x6001)]
    [InlineData("USB\\VID_1234&PID_5678", 0x1234, 0x5678)]
    [InlineData("USB\\vid_abcd&pid_ef01", 0xABCD, 0xEF01)]
    [InlineData("FTDIBUS\\VID_0403+PID_6001+FTXXXABC\\0000", 0x0403, 0x6001)]
    public void Parse_WithValidHardwareId_ExtractsCorrectValues(
        string hardwareId,
        ushort expectedVid,
        ushort expectedPid)
    {
        // Act
        var vidPid = VendorProductId.Parse(hardwareId);

        // Assert
        vidPid.VendorId.Should().Be(expectedVid);
        vidPid.ProductId.Should().Be(expectedPid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Parse_WithEmptyOrNullString_ReturnsZeroValues(string? hardwareId)
    {
        // Act
        var vidPid = VendorProductId.Parse(hardwareId!);

        // Assert
        vidPid.VendorId.Should().Be(0);
        vidPid.ProductId.Should().Be(0);
    }

    [Theory]
    [InlineData("NO_VID_OR_PID")]
    [InlineData("USB\\GENERIC\\12345")]
    [InlineData("SOME_RANDOM_STRING")]
    public void Parse_WithNoVidPid_ReturnsZeroValues(string hardwareId)
    {
        // Act
        var vidPid = VendorProductId.Parse(hardwareId);

        // Assert
        vidPid.VendorId.Should().Be(0);
        vidPid.ProductId.Should().Be(0);
    }

    [Fact]
    public void Parse_WithOnlyVid_ReturnsVidAndZeroPid()
    {
        // Act
        var vidPid = VendorProductId.Parse("USB\\VID_0403");

        // Assert
        vidPid.VendorId.Should().Be(0x0403);
        vidPid.ProductId.Should().Be(0);
    }

    [Fact]
    public void Parse_WithOnlyPid_ReturnsZeroVidAndPid()
    {
        // Act
        var vidPid = VendorProductId.Parse("USB\\PID_6001");

        // Assert
        vidPid.VendorId.Should().Be(0);
        vidPid.ProductId.Should().Be(0x6001);
    }

    [Fact]
    public void ToString_ReturnsFormattedString()
    {
        // Arrange
        var vidPid = VendorProductId.Create(0x0403, 0x6001);

        // Act
        var result = vidPid.ToString();

        // Assert
        result.Should().Be("VID:0x0403 PID:0x6001");
    }

    [Fact]
    public void Equality_WithSameValues_ReturnsTrue()
    {
        // Arrange
        var vidPid1 = VendorProductId.Create(0x0403, 0x6001);
        var vidPid2 = VendorProductId.Create(0x0403, 0x6001);

        // Assert
        vidPid1.Should().Be(vidPid2);
        (vidPid1 == vidPid2).Should().BeTrue();
    }

    [Fact]
    public void Equality_WithDifferentValues_ReturnsFalse()
    {
        // Arrange
        var vidPid1 = VendorProductId.Create(0x0403, 0x6001);
        var vidPid2 = VendorProductId.Create(0x1234, 0x5678);

        // Assert
        vidPid1.Should().NotBe(vidPid2);
        (vidPid1 != vidPid2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameValues_ReturnsSameHash()
    {
        // Arrange
        var vidPid1 = VendorProductId.Create(0x0403, 0x6001);
        var vidPid2 = VendorProductId.Create(0x0403, 0x6001);

        // Assert
        vidPid1.GetHashCode().Should().Be(vidPid2.GetHashCode());
    }
}
