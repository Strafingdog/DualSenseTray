using System.Text.RegularExpressions;

namespace DualSenseTray.Core.Protocol;

public static partial class BluetoothAddress
{
    /// <summary>Address from feature report 0x09: bytes 1-6, least significant first.</summary>
    public static string? FromPairingReport(ReadOnlySpan<byte> feature09)
    {
        if (feature09.Length < 7 || feature09[0] != 0x09) return null;
        var bytes = feature09.Slice(1, 6).ToArray();
        Array.Reverse(bytes);
        return Format(bytes);
    }

    /// <summary>Address from a BTHENUM instance id, e.g. "...\B&amp;1A2B3C4&amp;0&amp;123456789ABC_C00000000".</summary>
    public static string? FromInstanceId(string bthEnumInstanceId)
    {
        string last = bthEnumInstanceId[(bthEnumInstanceId.LastIndexOf('\\') + 1)..];
        var m = AddressInSegment().Match(last);
        return m.Success ? Format(Convert.FromHexString(m.Groups[1].Value)) : null;
    }

    private static string Format(byte[] bytes) => string.Join(':', bytes.Select(b => b.ToString("X2")));

    [GeneratedRegex("&([0-9A-F]{12})_", RegexOptions.IgnoreCase)]
    private static partial Regex AddressInSegment();
}
