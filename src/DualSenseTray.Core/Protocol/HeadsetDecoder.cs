using DualSenseTray.Core.Status;

namespace DualSenseTray.Core.Protocol;

/// <summary>Headset jack state from the byte after the battery status. Bit 0 = headphones, bit 1 = microphone; bit 3 (USB cable) is ignored.</summary>
public static class HeadsetDecoder
{
    public static HeadsetState FromFlags(byte jackFlags) =>
        (jackFlags & 0x02) != 0 ? HeadsetState.PluggedWithMic
        : (jackFlags & 0x01) != 0 ? HeadsetState.Plugged
        : HeadsetState.Nothing;
}
