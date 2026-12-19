using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Session;
using Microsoft.Win32.SafeHandles;
using static DualSenseTray.Interop.NativeHid;

namespace DualSenseTray.Hid;

/// <summary>A DualSense opened in shared mode. Reads input and feature reports; never writes to the controller.</summary>
public sealed class HidDevice : IDualSenseDevice
{
    private readonly SafeFileHandle _handle;
    private readonly FileStream _stream;
    private readonly int _inputLength, _featureLength;

    private HidDevice(HidDeviceInfo info, SafeFileHandle handle)
    {
        Id = info.Path;
        Transport = info.Transport;
        ParentInstanceId = info.ParentInstanceId;
        _inputLength = info.InputReportLength;
        _featureLength = info.FeatureReportLength;
        _handle = handle;
        _stream = new FileStream(handle, FileAccess.Read, bufferSize: 0, isAsync: true);
    }

    public string Id { get; }
    public Transport Transport { get; }
    public string? ParentInstanceId { get; }

    /// <summary>What we ask for when opening: read only (feature GETs don't need write access).</summary>
    public const uint DesiredAccess = GENERIC_READ;

    /// <summary>Opens the device shared. Throws UnauthorizedAccessException (access denied) or IOException (anything else).</summary>
    public static HidDevice Open(HidDeviceInfo info)
    {
        // Read access only: feature GETs work without write access, and holding write access would block
        // any program that opens the controller while refusing to share with writers.
        var handle = CreateFile(info.Path, DesiredAccess, FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            var message = new Win32Exception(error).Message;
            if (error == ERROR_ACCESS_DENIED) throw new UnauthorizedAccessException(message);
            throw new IOException(message, error);
        }
        return new HidDevice(info, handle);
    }

    public byte[]? ReadLatest(TimeSpan timeout)
    {
        HidD_FlushQueue(_handle);
        var buffer = new byte[_inputLength];
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            int n = _stream.ReadAsync(buffer, 0, buffer.Length, cts.Token).GetAwaiter().GetResult();
            if (n <= 0) throw new IOException("The device returned no data.");
            return n == buffer.Length ? buffer : buffer[..n];
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    public byte[]? GetFeature(byte reportId)
    {
        var buffer = new byte[_featureLength];
        buffer[0] = reportId;
        return HidD_GetFeature(_handle, buffer, buffer.Length) ? buffer : null;
    }

    public void Dispose() => _stream.Dispose();   // also closes the handle
}
