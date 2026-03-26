namespace UsbDeviceMonitor.Core.ValueObjects;

/// <summary>
/// Holds information about a process using a COM port.
/// </summary>
/// <param name="ProcessId">The process ID.</param>
/// <param name="ProcessName">The name of the process.</param>
/// <param name="ExecutablePath">The full path to the executable, if available.</param>
/// <param name="CommandLine">The command line used to start the process, if available.</param>
/// <param name="UserName">The user running the process, if available.</param>
/// <param name="StartTime">When the process started, if available.</param>
public sealed record ProcessInfo(
    int ProcessId,
    string ProcessName,
    string? ExecutablePath,
    string? CommandLine,
    string? UserName,
    DateTime? StartTime);
