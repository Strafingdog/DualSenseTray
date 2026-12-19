using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Session;

namespace DualSenseTray.Core.Tests.Session;

/// <summary>Replays queued reads (null = timeout once the queue is empty), serves canned features and records feature calls.</summary>
internal sealed class FakeDevice(string id, Transport transport, string? parentInstanceId = null) : IDualSenseDevice
{
    private readonly Queue<Func<byte[]?>> _reads = new();

    public string Id { get; } = id;
    public Transport Transport { get; } = transport;
    public string? ParentInstanceId { get; } = parentInstanceId;
    public Dictionary<byte, byte[]> Features { get; } = new();
    public List<byte> FeatureCalls { get; } = new();

    public FakeDevice Reads(params byte[][] reports)
    {
        foreach (var r in reports) _reads.Enqueue(() => r);
        return this;
    }

    public FakeDevice Timeout()
    {
        _reads.Enqueue(() => null);
        return this;
    }

    public FakeDevice Fails()
    {
        _reads.Enqueue(() => throw new IOException("The device is not connected."));
        return this;
    }

    public byte[]? ReadLatest(TimeSpan timeout) => _reads.Count > 0 ? _reads.Dequeue()() : null;

    public byte[]? GetFeature(byte reportId)
    {
        FeatureCalls.Add(reportId);
        return Features.TryGetValue(reportId, out var f) ? f : null;
    }

    public void Dispose() { }

    public static FakeDevice Usb(string id = "usb-1")
    {
        var d = new FakeDevice(id, Transport.Usb);
        d.Features[0x20] = Fixtures.Feature20;
        d.Features[0x09] = Fixtures.Feature09;
        return d;
    }

    public const string BtParent = @"BTHENUM\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&0CE6\B&1A2B3C4&0&123456789ABC_C00000000";

    public static FakeDevice Bluetooth(string id = "bt-1")
    {
        var d = new FakeDevice(id, Transport.Bluetooth, BtParent);
        d.Features[0x20] = Fixtures.Feature20;
        d.Features[0x09] = Fixtures.Feature09;
        d.Features[0x05] = new byte[41];
        return d;
    }

    /// <summary>The USB fixture with its status byte (index 53) replaced.</summary>
    public static byte[] UsbStatus(byte status)
    {
        var r = Fixtures.UsbReport;
        r[53] = status;
        return r;
    }
}
