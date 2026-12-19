using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Core.Tests.Protocol;

public class HeadsetDecoderTests
{
    [Theory]
    [InlineData(0x08, HeadsetState.Nothing)]          // USB, nothing plugged in (bit 3 = cable)
    [InlineData(0x09, HeadsetState.Plugged)]          // USB, headphones
    [InlineData(0x0B, HeadsetState.PluggedWithMic)]   // USB, headset with mic
    [InlineData(0x00, HeadsetState.Nothing)]          // Bluetooth, nothing plugged in
    [InlineData(0x01, HeadsetState.Plugged)]          // Bluetooth, headphones
    [InlineData(0x03, HeadsetState.PluggedWithMic)]   // Bluetooth, headset with mic
    public void FromFlags_ReadsBits0And1Only(byte flags, HeadsetState expected) =>
        Assert.Equal(expected, HeadsetDecoder.FromFlags(flags));
}
