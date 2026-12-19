using System.Runtime.InteropServices;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Interop;
using static DualSenseTray.Interop.NativeHid;

namespace DualSenseTray.Hid;

public sealed record HidDeviceInfo(string Path, ushort VendorId, ushort ProductId, int InputReportLength,
    int FeatureReportLength, Transport Transport, string? ParentInstanceId);

/// <summary>Finds connected DualSense controllers among Windows' HID devices.</summary>
public static class HidEnumerator
{
    public static IReadOnlyList<HidDeviceInfo> FindDualSenses()
    {
        var found = new List<HidDeviceInfo>();
        HidD_GetHidGuid(out var hidGuid);
        IntPtr set = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (set == new IntPtr(-1)) return found;
        try
        {
            var iface = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hidGuid, i, ref iface); i++)
            {
                if (Describe(set, ref iface) is { } info) found.Add(info);
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
        return found;
    }

    private static HidDeviceInfo? Describe(IntPtr set, ref SP_DEVICE_INTERFACE_DATA iface)
    {
        var devInfo = new SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>() };
        SetupDiGetDeviceInterfaceDetail(set, ref iface, IntPtr.Zero, 0, out int size, ref devInfo);
        if (size <= 0) return null;

        IntPtr detail = Marshal.AllocHGlobal(size);
        string path;
        try
        {
            // SP_DEVICE_INTERFACE_DETAIL_DATA_W: cbSize is 8 on 64-bit, 6 on 32-bit; the path follows the DWORD.
            Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
            if (!SetupDiGetDeviceInterfaceDetail(set, ref iface, detail, size, out _, ref devInfo)) return null;
            path = Marshal.PtrToStringUni(detail + 4) ?? "";
        }
        finally
        {
            Marshal.FreeHGlobal(detail);
        }

        // Skip other vendors' devices without opening them (this runs every tick while no controller is connected).
        if (!DeviceIdentity.MightBeSonyPath(path)) return null;

        // Access 0: query attributes without contending with Steam or games for the device.
        using var handle = CreateFile(path, 0, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (handle.IsInvalid) return null;

        var attrs = new HIDD_ATTRIBUTES { Size = Marshal.SizeOf<HIDD_ATTRIBUTES>() };
        if (!HidD_GetAttributes(handle, ref attrs) || !DeviceIdentity.IsDualSense(attrs.VendorID, attrs.ProductID)) return null;

        if (!HidD_GetPreparsedData(handle, out IntPtr preparsed)) return null;
        HIDP_CAPS caps;
        try
        {
            if (HidP_GetCaps(preparsed, out caps) != HIDP_STATUS_SUCCESS) return null;
        }
        finally
        {
            HidD_FreePreparsedData(preparsed);
        }

        // Something faking the controller's ids but with odd report sizes isn't a DualSense; don't keep reopening it.
        if (!DeviceIdentity.HasPlausibleReportSizes(caps.InputReportByteLength, caps.FeatureReportByteLength)) return null;

        var transport = DeviceIdentity.TransportFromPath(path);
        string? parent = transport == Transport.Bluetooth ? FindBthEnumAncestor(devInfo.DevInst) : null;
        return new HidDeviceInfo(path, attrs.VendorID, attrs.ProductID, caps.InputReportByteLength,
            caps.FeatureReportByteLength, transport, parent);
    }

    /// <summary>Walks up the device tree to the BTHENUM node, whose instance id carries the controller's address.</summary>
    private static string? FindBthEnumAncestor(uint devInst)
    {
        uint node = devInst;
        for (int depth = 0; depth < 4; depth++)
        {
            if (CM_Get_Parent(out uint parent, node, 0) != CR_SUCCESS) return null;
            var buffer = new char[512];
            if (CM_Get_Device_ID(parent, buffer, buffer.Length, 0) != CR_SUCCESS) return null;
            string id = new string(buffer).TrimEnd('\0');
            if (id.StartsWith(@"BTHENUM\", StringComparison.OrdinalIgnoreCase)) return id;
            node = parent;
        }
        return null;
    }
}
