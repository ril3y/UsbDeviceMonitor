using UsbDeviceMonitor.Core.Events;

namespace UsbDeviceMonitor.Core.Interfaces;

/// <summary>
/// Manages the history of device events.
/// </summary>
public interface IEventHistoryService
{
    /// <summary>
    /// Gets the most recent device events.
    /// </summary>
    /// <param name="count">Maximum number of events to return.</param>
    /// <returns>A read-only list of recent events, newest first.</returns>
    IReadOnlyList<DeviceEventBase> GetRecentEvents(int count = 100);

    /// <summary>
    /// Records a device event.
    /// </summary>
    /// <param name="deviceEvent">The event to record.</param>
    void RecordEvent(DeviceEventBase deviceEvent);

    /// <summary>
    /// Clears all recorded events.
    /// </summary>
    void Clear();

    /// <summary>
    /// Exports the event history to a file.
    /// </summary>
    /// <param name="filePath">The file path to export to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportAsync(string filePath, CancellationToken cancellationToken = default);
}
