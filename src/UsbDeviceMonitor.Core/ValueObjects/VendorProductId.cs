namespace UsbDeviceMonitor.Core.ValueObjects;

/// <summary>
/// Represents the USB Vendor ID (VID) and Product ID (PID) combination.
/// </summary>
/// <remarks>
/// VID is a 16-bit identifier assigned by the USB-IF to device manufacturers.
/// PID is a 16-bit identifier assigned by the vendor to specific products.
/// Together they uniquely identify a USB device model.
/// </remarks>
public readonly record struct VendorProductId
{
    /// <summary>
    /// Gets the USB Vendor ID.
    /// </summary>
    public ushort VendorId { get; }

    /// <summary>
    /// Gets the USB Product ID.
    /// </summary>
    public ushort ProductId { get; }

    /// <summary>
    /// Gets the Vendor ID as a hexadecimal string (e.g., "0x0403").
    /// </summary>
    public string VendorIdHex => $"0x{VendorId:X4}";

    /// <summary>
    /// Gets the Product ID as a hexadecimal string (e.g., "0x6001").
    /// </summary>
    public string ProductIdHex => $"0x{ProductId:X4}";

    private VendorProductId(ushort vendorId, ushort productId)
    {
        VendorId = vendorId;
        ProductId = productId;
    }

    /// <summary>
    /// Creates a new VendorProductId from explicit values.
    /// </summary>
    public static VendorProductId Create(ushort vendorId, ushort productId)
    {
        return new VendorProductId(vendorId, productId);
    }

    /// <summary>
    /// Parses VID and PID from a hardware ID string.
    /// </summary>
    /// <param name="hardwareId">Hardware ID string (e.g., "USB\VID_0403&amp;PID_6001").</param>
    /// <returns>Parsed VendorProductId, or zero values if parsing fails.</returns>
    public static VendorProductId Parse(string hardwareId)
    {
        if (string.IsNullOrWhiteSpace(hardwareId))
        {
            return new VendorProductId(0, 0);
        }

        var vid = ExtractId(hardwareId, "VID_");
        var pid = ExtractId(hardwareId, "PID_");
        return new VendorProductId(vid, pid);
    }

    private static ushort ExtractId(string source, string prefix)
    {
        var startIndex = source.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (startIndex < 0)
        {
            return 0;
        }

        startIndex += prefix.Length;
        var endIndex = startIndex;

        while (endIndex < source.Length && IsHexDigit(source[endIndex]))
        {
            endIndex++;
        }

        if (endIndex == startIndex)
        {
            return 0;
        }

        var hexValue = source[startIndex..endIndex];

        if (ushort.TryParse(hexValue, System.Globalization.NumberStyles.HexNumber, null, out var result))
        {
            return result;
        }

        return 0;
    }

    private static bool IsHexDigit(char c)
    {
        return c is (>= '0' and <= '9') or (>= 'A' and <= 'F') or (>= 'a' and <= 'f');
    }

    /// <summary>
    /// Returns a string representation of the VID/PID pair.
    /// </summary>
    public override string ToString() => $"VID:{VendorIdHex} PID:{ProductIdHex}";
}
