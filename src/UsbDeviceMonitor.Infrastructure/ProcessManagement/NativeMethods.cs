using System.Runtime.InteropServices;

namespace UsbDeviceMonitor.Infrastructure.ProcessManagement;

/// <summary>
/// P/Invoke declarations for Windows NT APIs used for handle enumeration.
/// </summary>
internal static class NativeMethods
{
    // NT Status codes
    public const uint StatusSuccess = 0x00000000;
    public const uint StatusInfoLengthMismatch = 0xC0000004;

    // System information class
    public const int SystemHandleInformation = 16;

    // Object information class
    public const int ObjectNameInformation = 1;
    public const int ObjectTypeInformation = 2;

    // Process access rights
    public const uint ProcessDupHandle = 0x0040;
    public const uint ProcessQueryInformation = 0x0400;

    // Handle access rights
    public const uint DuplicateSameAccess = 0x00000002;

    /// <summary>
    /// Handle table entry from NtQuerySystemInformation.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SystemHandleTableEntryInfo
    {
        public ushort UniqueProcessId;
        public ushort CreatorBackTraceIndex;
        public byte ObjectTypeIndex;
        public byte HandleAttributes;
        public ushort HandleValue;
        public IntPtr Object;
        public uint GrantedAccess;
    }

    /// <summary>
    /// Unicode string structure used by NT APIs.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct UnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public IntPtr Buffer;
    }

    /// <summary>
    /// Object name information structure.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ObjectNameInformationStruct
    {
        public UnicodeString Name;
    }

    /// <summary>
    /// Object type information structure.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ObjectTypeInformationStruct
    {
        public UnicodeString TypeName;
        public uint TotalNumberOfObjects;
        public uint TotalNumberOfHandles;
        // Additional fields exist but we only need TypeName
    }

    [DllImport("ntdll.dll")]
    public static extern uint NtQuerySystemInformation(
        int systemInformationClass,
        IntPtr systemInformation,
        int systemInformationLength,
        out int returnLength);

    [DllImport("ntdll.dll")]
    public static extern uint NtQueryObject(
        IntPtr handle,
        int objectInformationClass,
        IntPtr objectInformation,
        int objectInformationLength,
        out int returnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr OpenProcess(
        uint processAccess,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
        int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DuplicateHandle(
        IntPtr sourceProcessHandle,
        IntPtr sourceHandle,
        IntPtr targetProcessHandle,
        out IntPtr targetHandle,
        uint desiredAccess,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
        uint options);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll")]
    public static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern uint QueryDosDevice(
        string? deviceName,
        IntPtr targetPath,
        uint maxLength);
}
