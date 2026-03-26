using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Core.ValueObjects;

namespace UsbDeviceMonitor.Infrastructure.ProcessManagement;

/// <summary>
/// Service that uses NtQuerySystemInformation handle enumeration to find processes using COM ports.
/// </summary>
public sealed class ComPortProcessService : IComPortProcessService
{
    private readonly ILogger<ComPortProcessService> _logger;
    private static byte? _fileObjectTypeIndex;
    private static readonly object _typeIndexLock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ComPortProcessService"/> class.
    /// </summary>
    public ComPortProcessService(ILogger<ComPortProcessService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<ProcessInfo?> GetProcessUsingPortAsync(string comPort, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(comPort);

        // Add a 10 second timeout to prevent hanging
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            return await Task.Run(() => GetProcessUsingPort(comPort, linkedCts.Token), linkedCts.Token);
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
        {
            _logger.LogWarning("Process lookup timed out for {ComPort}", comPort);
            return null;
        }
    }

    private ProcessInfo? GetProcessUsingPort(string comPort, CancellationToken cancellationToken)
    {
        // Normalize COM port name (e.g., "COM5" -> "COM5")
        var portName = comPort.ToUpperInvariant();
        if (!portName.StartsWith("COM"))
        {
            portName = "COM" + portName;
        }

        _logger.LogDebug("Looking for process using {PortName}", portName);

        // Get the NT device path for this COM port (e.g., "\Device\Serial0")
        var devicePath = GetDevicePath(portName);
        if (string.IsNullOrEmpty(devicePath))
        {
            _logger.LogWarning("Could not resolve device path for {PortName}", portName);
            return null;
        }

        _logger.LogDebug("Device path for {PortName} is {DevicePath}", portName, devicePath);

        cancellationToken.ThrowIfCancellationRequested();

        // Find process with handle to this device
        var processId = FindProcessWithHandle(devicePath, cancellationToken);
        if (processId == null)
        {
            _logger.LogDebug("No process found using {PortName}", portName);
            return null;
        }

        _logger.LogDebug("Found process {ProcessId} using {PortName}", processId, portName);

        return GetExtendedProcessInfo(processId.Value);
    }

    private string? GetDevicePath(string comPort)
    {
        const int maxPath = 260;
        var buffer = Marshal.AllocHGlobal(maxPath * 2); // Unicode chars
        try
        {
            var result = NativeMethods.QueryDosDevice(comPort, buffer, maxPath);
            if (result == 0)
            {
                _logger.LogDebug("QueryDosDevice failed for {ComPort}", comPort);
                return null;
            }

            return Marshal.PtrToStringUni(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private int? FindProcessWithHandle(string devicePath, CancellationToken cancellationToken)
    {
        var currentProcessId = Environment.ProcessId;
        var currentProcess = NativeMethods.GetCurrentProcess();
        var fileTypeIndex = GetFileObjectTypeIndex();
        cancellationToken.ThrowIfCancellationRequested();

        // Get all system handles
        var bufferSize = 0x10000; // Start with 64KB
        var buffer = IntPtr.Zero;

        try
        {
            // Keep increasing buffer until we have enough
            while (true)
            {
                buffer = Marshal.AllocHGlobal(bufferSize);
                var status = NativeMethods.NtQuerySystemInformation(
                    NativeMethods.SystemHandleInformation,
                    buffer,
                    bufferSize,
                    out var returnLength);

                if (status == NativeMethods.StatusInfoLengthMismatch)
                {
                    Marshal.FreeHGlobal(buffer);
                    buffer = IntPtr.Zero;
                    bufferSize = returnLength + 0x10000; // Add extra for safety
                    continue;
                }

                if (status != NativeMethods.StatusSuccess)
                {
                    _logger.LogWarning("NtQuerySystemInformation failed with status 0x{Status:X8}", status);
                    return null;
                }

                break;
            }

            // Parse handle information
            var handleCount = Marshal.ReadInt32(buffer);
            var entrySize = Marshal.SizeOf<NativeMethods.SystemHandleTableEntryInfo>();
            var entryOffset = IntPtr.Size; // Handle count is followed by entries

            _logger.LogDebug("Scanning {HandleCount} handles (filtering for type {FileType})", handleCount, fileTypeIndex);

            // Group handles by process to minimize OpenProcess calls
            // Only collect File-type handles to dramatically reduce work
            var processHandles = new Dictionary<int, List<ushort>>();
            var filteredCount = 0;

            for (var i = 0; i < handleCount; i++)
            {
                var entryPtr = buffer + entryOffset + (i * entrySize);
                var entry = Marshal.PtrToStructure<NativeMethods.SystemHandleTableEntryInfo>(entryPtr);

                // Skip if not a File handle (this filters out ~90% of handles)
                if (fileTypeIndex.HasValue && entry.ObjectTypeIndex != fileTypeIndex.Value)
                    continue;

                var processId = entry.UniqueProcessId;
                if (processId == currentProcessId || processId == 0 || processId == 4) // Skip self, idle, system
                    continue;

                filteredCount++;
                if (!processHandles.TryGetValue(processId, out var list))
                {
                    list = new List<ushort>();
                    processHandles[processId] = list;
                }
                list.Add(entry.HandleValue);
            }

            _logger.LogDebug("Filtered to {FilteredCount} file handles across {ProcessCount} processes",
                filteredCount, processHandles.Count);

            // Check each process's handles
            foreach (var (processId, handles) in processHandles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var processHandle = NativeMethods.OpenProcess(
                    NativeMethods.ProcessDupHandle,
                    false,
                    processId);

                if (processHandle == IntPtr.Zero)
                    continue;

                try
                {
                    foreach (var handleValue in handles)
                    {
                        if (IsHandleToDevice(processHandle, (IntPtr)handleValue, currentProcess, devicePath))
                        {
                            return processId;
                        }
                    }
                }
                finally
                {
                    NativeMethods.CloseHandle(processHandle);
                }
            }

            return null;
        }
        finally
        {
            if (buffer != IntPtr.Zero)
                Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>
    /// Discovers the object type index for "File" handles by examining our own handles.
    /// This is cached for the lifetime of the process.
    /// </summary>
    private byte? GetFileObjectTypeIndex()
    {
        if (_fileObjectTypeIndex.HasValue)
            return _fileObjectTypeIndex;

        lock (_typeIndexLock)
        {
            if (_fileObjectTypeIndex.HasValue)
                return _fileObjectTypeIndex;

            try
            {
                // Open a temp file to get a definite File handle
                var tempPath = Path.GetTempFileName();
                using (var fs = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var ourHandle = fs.SafeFileHandle.DangerousGetHandle();
                    var ourPid = Environment.ProcessId;

                    // Query system handles and find our temp file handle
                    var bufferSize = 0x10000;
                    var buffer = IntPtr.Zero;

                    try
                    {
                        while (true)
                        {
                            buffer = Marshal.AllocHGlobal(bufferSize);
                            var status = NativeMethods.NtQuerySystemInformation(
                                NativeMethods.SystemHandleInformation,
                                buffer,
                                bufferSize,
                                out var returnLength);

                            if (status == NativeMethods.StatusInfoLengthMismatch)
                            {
                                Marshal.FreeHGlobal(buffer);
                                buffer = IntPtr.Zero;
                                bufferSize = returnLength + 0x10000;
                                continue;
                            }
                            if (status != NativeMethods.StatusSuccess)
                                break;
                            break;
                        }

                        if (buffer != IntPtr.Zero)
                        {
                            var handleCount = Marshal.ReadInt32(buffer);
                            var entrySize = Marshal.SizeOf<NativeMethods.SystemHandleTableEntryInfo>();
                            var entryOffset = IntPtr.Size;

                            for (var i = 0; i < handleCount; i++)
                            {
                                var entryPtr = buffer + entryOffset + (i * entrySize);
                                var entry = Marshal.PtrToStructure<NativeMethods.SystemHandleTableEntryInfo>(entryPtr);

                                if (entry.UniqueProcessId == ourPid && (IntPtr)entry.HandleValue == ourHandle)
                                {
                                    _fileObjectTypeIndex = entry.ObjectTypeIndex;
                                    _logger.LogDebug("Detected File object type index: {TypeIndex}", _fileObjectTypeIndex);
                                    break;
                                }
                            }
                        }
                    }
                    finally
                    {
                        if (buffer != IntPtr.Zero)
                            Marshal.FreeHGlobal(buffer);
                    }
                }
                File.Delete(tempPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not determine File object type index, will scan all handles");
            }

            return _fileObjectTypeIndex;
        }
    }

    private bool IsHandleToDevice(IntPtr processHandle, IntPtr handleValue, IntPtr currentProcess, string targetDevicePath)
    {
        IntPtr duplicatedHandle = IntPtr.Zero;
        try
        {
            // Duplicate the handle to our process so we can query it
            if (!NativeMethods.DuplicateHandle(
                processHandle,
                handleValue,
                currentProcess,
                out duplicatedHandle,
                0,
                false,
                NativeMethods.DuplicateSameAccess))
            {
                return false;
            }

            // Query the object name
            var objectName = GetObjectName(duplicatedHandle);
            if (string.IsNullOrEmpty(objectName))
                return false;

            // Check if this handle points to our target device
            return objectName.Equals(targetDevicePath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
        finally
        {
            if (duplicatedHandle != IntPtr.Zero)
                NativeMethods.CloseHandle(duplicatedHandle);
        }
    }

    private string? GetObjectName(IntPtr handle)
    {
        var bufferSize = 0x1000; // 4KB should be enough for object names
        var buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            var status = NativeMethods.NtQueryObject(
                handle,
                NativeMethods.ObjectNameInformation,
                buffer,
                bufferSize,
                out _);

            if (status != NativeMethods.StatusSuccess)
                return null;

            var nameInfo = Marshal.PtrToStructure<NativeMethods.ObjectNameInformationStruct>(buffer);
            if (nameInfo.Name.Length == 0 || nameInfo.Name.Buffer == IntPtr.Zero)
                return null;

            return Marshal.PtrToStringUni(nameInfo.Name.Buffer, nameInfo.Name.Length / 2);
        }
        catch
        {
            return null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private ProcessInfo GetExtendedProcessInfo(int processId)
    {
        var processName = "Unknown";
        string? executablePath = null;
        string? commandLine = null;
        string? userName = null;
        DateTime? startTime = null;

        // Fast path: use Process class directly (no WMI)
        try
        {
            using var process = Process.GetProcessById(processId);
            processName = process.ProcessName;
            startTime = process.StartTime;

            try
            {
                executablePath = process.MainModule?.FileName;
            }
            catch (Exception)
            {
                // Access denied for elevated processes
            }
        }
        catch (ArgumentException)
        {
            // Process no longer exists
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not get basic process info for PID {ProcessId}", processId);
        }

        // Only use WMI if we couldn't get the executable path (slower but works for elevated processes)
        if (executablePath == null)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    $"SELECT CommandLine, ExecutablePath FROM Win32_Process WHERE ProcessId = {processId}");

                using var results = searcher.Get();
                foreach (var obj in results)
                {
                    using (obj)
                    {
                        commandLine ??= obj["CommandLine"]?.ToString();
                        executablePath ??= obj["ExecutablePath"]?.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Could not get WMI process info for PID {ProcessId}", processId);
            }
        }

        // Skip GetOwner WMI call - it's slow and rarely needed
        // User can see the owner in Task Manager if needed

        return new ProcessInfo(
            processId,
            processName,
            executablePath,
            commandLine,
            userName,
            startTime);
    }

    /// <inheritdoc />
    public Task<bool> KillProcessAsync(int processId, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => KillProcess(processId), cancellationToken);
    }

    private bool KillProcess(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            _logger.LogInformation("Killing process {ProcessName} (PID: {ProcessId})",
                process.ProcessName, processId);

            process.Kill(entireProcessTree: true);
            process.WaitForExit(5000);

            _logger.LogInformation("Process {ProcessId} terminated successfully", processId);
            return true;
        }
        catch (ArgumentException)
        {
            // Process no longer exists - that's fine
            _logger.LogDebug("Process {ProcessId} no longer exists", processId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to kill process {ProcessId}", processId);
            return false;
        }
    }
}
