namespace DualSenseTray.Core.Tests;

/// <summary>Real captures from a DualSense (19 Dec 2026), with its Bluetooth address replaced by a made-up one. Each property returns a fresh copy.</summary>
internal static class Fixtures
{
    public static byte[] Hex(string hex) => Convert.FromHexString(hex.Replace(" ", ""));

    /// <summary>USB input report 0x01: level 6, charging, JackFlags 0x08.</summary>
    public static byte[] UsbReport => Hex(
        "01 7F 82 7F 83 00 00 0E 08 00 00 00 D9 27 29 52 03 00 09 00 FD FF 1D 00 A6 1F B0 05 12 02 17 59 " +
        "0B 8B 00 20 37 87 02 65 40 FE 09 09 00 00 00 00 00 34 1A 17 59 16 08 00 57 2D 1B 9C 89 74 B3 5E");

    /// <summary>USB input report with a headset (mic) plugged in: level 7, charging, JackFlags 0x0B.</summary>
    public static byte[] UsbHeadsetReport => Hex(
        "01 82 7F 7F 81 00 00 F6 08 00 00 00 C1 34 36 52 04 00 08 00 FF FF 27 FE 6E 1F 1D 06 1B 47 CF BC " +
        "0C 8B 00 20 37 87 02 65 40 FE 09 09 00 00 00 00 00 2D 5E CF BC 17 0B 01 15 DD 8F 45 D7 8B C3 56");

    /// <summary>Feature report 0x20 (firmware info).</summary>
    public static byte[] Feature20 => Hex(
        "20 4D 61 72 20 31 37 20 32 30 32 36 31 36 3A 31 38 3A 31 35 03 00 0E 00 16 09 00 00 0A 00 0D 01 " +
        "00 C8 01 00 00 00 00 00 00 00 00 00 41 06 00 00 0E 00 04 00 0A 00 02 00 0A 00 00 00 00 00 00 00");

    /// <summary>Feature report 0x09 (pairing info, address reversed in bytes 1-6).</summary>
    public static byte[] Feature09 => Hex("09 BC 9A 78 56 34 12 08 25 00 00 00 00 00 00 00 00 00 00 00");

    /// <summary>Bluetooth full report 0x31, on battery: level 7, discharging, JackFlags 0x00.</summary>
    public static byte[] BtFullReport => Hex(
        "31 B1 82 80 82 81 00 00 01 08 00 00 00 9C 32 6D 22 04 00 0A 00 FF FF 60 00 1F 1F DD 07 B1 FA 58 " +
        "16 09 80 00 00 00 80 00 00 00 00 09 09 00 00 00 00 00 F5 FE 58 16 07 00 00 C9 09 39 12 C8 55 E7 " +
        "52 00 00 00 00 00 00 00 00 00 EF 4B 0D 34");

    /// <summary>Bluetooth simple report 0x01 (no battery data), padded to the 78-byte input length.</summary>
    public static byte[] BtSimpleReport
    {
        get
        {
            var b = new byte[78];
            Hex("01 82 80 82 81 08 00 20").CopyTo(b, 0);
            return b;
        }
    }

    /// <summary>Builds a 78-byte 0x31 report with the same payload as a USB report (shifted by one byte).</summary>
    public static byte[] BluetoothFullFrom(byte[] usb)
    {
        var b = new byte[78];
        b[0] = 0x31;
        b[1] = 0x00;
        Array.Copy(usb, 1, b, 2, 63);
        return b;
    }
}
