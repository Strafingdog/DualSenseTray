using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace DualSenseTray.Core.Protocol;

/// <summary>Firmware details from feature report 0x20.</summary>
public sealed record FirmwareInfo(DateTime Built, ushort UpdateVersion)
{
    private const int MinLength = 46;

    public static FirmwareInfo? Parse(ReadOnlySpan<byte> feature20)
    {
        if (feature20.Length < MinLength || feature20[0] != 0x20) return null;

        // C __DATE__ ("Mar  7 2026", day space-padded) at [1..11], __TIME__ ("16:18:15") at [12..19].
        string date = Encoding.ASCII.GetString(feature20.Slice(1, 11)).Replace("  ", " ");
        string time = Encoding.ASCII.GetString(feature20.Slice(12, 8));
        if (!DateTime.TryParseExact($"{date} {time}", "MMM d yyyy HH:mm:ss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var built))
            return null;

        return new FirmwareInfo(built, BinaryPrimitives.ReadUInt16LittleEndian(feature20.Slice(44, 2)));
    }

    public string DisplayText => string.Create(CultureInfo.InvariantCulture,
        $"{UpdateVersion >> 8:X2}.{UpdateVersion & 0xFF:X2} \u00B7 built {Built:d MMM yyyy}");
}
