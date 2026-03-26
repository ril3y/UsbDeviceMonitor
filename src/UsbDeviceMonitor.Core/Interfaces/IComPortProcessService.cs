using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Service for finding and managing processes that are using COM ports.
/// </summary>
public interface IComPortProcessService
{
    /// <summary>
    /// Gets information about the process currently using the specified COM port.
    /// </summary>
    /// <param name="comPort">The COM port name (e.g., "COM3").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Process information if a process is using the port, or null if no process is using it.</returns>
    Task<ProcessInfo?> GetProcessUsingPortAsync(string comPort, CancellationToken cancellationToken = default);

    /// <summary>
    /// Attempts to terminate the process with the specified ID.
    /// </summary>
    /// <param name="processId">The process ID to terminate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the process was successfully terminated, false otherwise.</returns>
    Task<bool> KillProcessAsync(int processId, CancellationToken cancellationToken = default);
}
