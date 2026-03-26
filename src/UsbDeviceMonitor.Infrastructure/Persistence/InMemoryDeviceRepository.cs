using System.Collections.Concurrent;
using UsbDeviceMonitor.Core.Entities;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Infrastructure.Persistence;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="IDeviceRepository"/>.
/// </summary>
public sealed class InMemoryDeviceRepository : IDeviceRepository
{
    private readonly ConcurrentDictionary<DeviceId, UsbDevice> _devices = new();

    /// <inheritdoc />
    public IReadOnlyCollection<UsbDevice> GetAllDevices()
    {
        return _devices.Values.ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public UsbDevice? GetById(DeviceId id)
    {
        return _devices.TryGetValue(id, out var device) ? device : null;
    }

    /// <inheritdoc />
    public void AddOrUpdate(UsbDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _devices.AddOrUpdate(device.Id, device, (_, _) => device);
    }

    /// <inheritdoc />
    public void Remove(DeviceId id)
    {
        _devices.TryRemove(id, out _);
    }

    /// <inheritdoc />
    public void Clear()
    {
        _devices.Clear();
    }
}
