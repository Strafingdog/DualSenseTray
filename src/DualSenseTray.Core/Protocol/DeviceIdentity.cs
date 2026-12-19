namespace DualSenseTray.Core.Protocol;

public static class DeviceIdentity
{
    public const ushort SonyVendorId = 0x054C;
    public const ushort DualSenseProductId = 0x0CE6;
    public const ushort DualSenseEdgeProductId = 0x0DF2;

    /// <summary>Bluetooth HID service class GUID; appears in the device path of Bluetooth HID devices.</summary>
    private const string BluetoothHidService = "00001124-0000-1000-8000-00805f9b34fb";

    public static bool IsDualSense(ushort vendorId, ushort productId) =>
        vendorId == SonyVendorId && productId is DualSenseProductId or DualSenseEdgeProductId;

    /// <summary>A real DualSense has 64-byte (USB) or 78-byte (Bluetooth) input reports and feature reports of at least 64 bytes.</summary>
    public static bool HasPlausibleReportSizes(int inputLength, int featureLength) => inputLength >= 64 && featureLength >= 64;

    /// <summary>Cheap pre-check before opening a device: Sony's vendor id appears in both USB and Bluetooth paths.</summary>
    public static bool MightBeSonyPath(string devicePath) =>
        devicePath.Contains("vid_054c", StringComparison.OrdinalIgnoreCase)
        || devicePath.Contains("vid&0002054c", StringComparison.OrdinalIgnoreCase);

    public static Transport TransportFromPath(string devicePath) =>
        devicePath.Contains(BluetoothHidService, StringComparison.OrdinalIgnoreCase) ? Transport.Bluetooth : Transport.Usb;

    /// <summary>The first USB device, else the first Bluetooth one, else default.</summary>
    public static T? Choose<T>(IEnumerable<T> devices, Func<T, Transport> transportOf)
    {
        T? bluetooth = default;
        bool haveBluetooth = false;
        foreach (var d in devices)
        {
            if (transportOf(d) == Transport.Usb) return d;
            if (!haveBluetooth) { bluetooth = d; haveBluetooth = true; }
        }
        return bluetooth;
    }
}
