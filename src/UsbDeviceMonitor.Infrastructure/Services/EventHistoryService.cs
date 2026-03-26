using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Options;
using UsbDeviceMonitor.Application.Settings;
using UsbDeviceMonitor.Core.Events;
using UsbDeviceMonitor.Core.Interfaces;

namespace UsbDeviceMonitor.Infrastructure.Services;

/// <summary>
/// In-memory implementation of <see cref="IEventHistoryService"/>.
/// </summary>
public sealed class EventHistoryService : IEventHistoryService
{
    private readonly IOptions<MonitorSettings> _settings;
    private readonly ConcurrentQueue<DeviceEventBase> _events = new();
    private readonly object _trimLock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="EventHistoryService"/> class.
    /// </summary>
    public EventHistoryService(IOptions<MonitorSettings> settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <inheritdoc />
    public IReadOnlyList<DeviceEventBase> GetRecentEvents(int count = 100)
    {
        var maxCount = Math.Min(count, _settings.Value.MaxHistoryEvents);
        return _events.TakeLast(maxCount).Reverse().ToList();
    }

    /// <inheritdoc />
    public void RecordEvent(DeviceEventBase deviceEvent)
    {
        ArgumentNullException.ThrowIfNull(deviceEvent);
        _events.Enqueue(deviceEvent);
        TrimIfNeeded();
    }

    /// <inheritdoc />
    public void Clear()
    {
        while (_events.TryDequeue(out _))
        {
            // Drain the queue
        }
    }

    /// <inheritdoc />
    public async Task ExportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var events = _events.ToList();
        var sb = new StringBuilder();

        // CSV header
        sb.AppendLine("Timestamp,EventType,DeviceId,DeviceName");

        foreach (var evt in events)
        {
            var eventType = evt switch
            {
                DeviceConnectedEvent => "Connected",
                DeviceDisconnectedEvent => "Disconnected",
                DeviceUpdatedEvent => "Updated",
                _ => "Unknown"
            };

            // Escape CSV fields
            var deviceId = EscapeCsvField(evt.DeviceId.Value);
            var deviceName = EscapeCsvField(evt.DeviceName);

            sb.AppendLine($"{evt.Timestamp:O},{eventType},{deviceId},{deviceName}");
        }

        await File.WriteAllTextAsync(filePath, sb.ToString(), cancellationToken);
    }

    private static string EscapeCsvField(string field)
    {
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n'))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }
        return field;
    }

    private void TrimIfNeeded()
    {
        var maxEvents = _settings.Value.MaxHistoryEvents;
        if (_events.Count <= maxEvents)
        {
            return;
        }

        lock (_trimLock)
        {
            while (_events.Count > maxEvents && _events.TryDequeue(out _))
            {
                // Dequeue excess events
            }
        }
    }
}
