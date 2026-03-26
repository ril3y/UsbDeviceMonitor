namespace UsbDeviceMonitor.Core.Enums;

/// <summary>
/// Categorizes USB devices by their primary function.
/// </summary>
public enum DeviceType
{
    /// <summary>
    /// Device type could not be determined.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Serial port device (COM port).
    /// </summary>
    SerialPort = 1,

    /// <summary>
    /// Mass storage device (USB drive, external HDD).
    /// </summary>
    MassStorage = 2,

    /// <summary>
    /// Human Interface Device (keyboard, mouse, gamepad).
    /// </summary>
    HumanInterfaceDevice = 3,

    /// <summary>
    /// USB hub.
    /// </summary>
    Hub = 4,

    /// <summary>
    /// Audio device (headphones, microphone, DAC).
    /// </summary>
    AudioDevice = 5,

    /// <summary>
    /// Video device (webcam, capture card).
    /// </summary>
    VideoDevice = 6,

    /// <summary>
    /// Printer or scanner.
    /// </summary>
    Printer = 7,

    /// <summary>
    /// Network adapter.
    /// </summary>
    NetworkAdapter = 8,

    /// <summary>
    /// Other device type not specifically categorized.
    /// </summary>
    Other = 99
}
