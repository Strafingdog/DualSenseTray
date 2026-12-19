using System.IO;
using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Session;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;
using DualSenseTray.Hid;

namespace DualSenseTray.Tests.Monitor;

public class ControllerMonitorTests
{
    private static readonly HidDeviceInfo Info = new(@"\\?\HID#VID_054C&PID_0CE6&MI_03#x#{guid}", 0x054C, 0x0CE6, 64, 64, Transport.Usb, null);

    private static byte[] UsbReport(byte status)
    {
        var r = new byte[64];
        r[0] = 0x01;
        r[53] = status;
        r[54] = 0x08;
        return r;
    }

    private sealed class FakeDevice(Func<byte[]?> read) : IDualSenseDevice
    {
        public string Id => Info.Path;
        public Transport Transport => Transport.Usb;
        public string? ParentInstanceId => null;
        public byte[]? ReadLatest(TimeSpan timeout) => read();
        public byte[]? GetFeature(byte reportId) => null;
        public void Dispose() { }
    }

    private sealed class Harness
    {
        public readonly List<SessionUpdate> Updates = new();
        public readonly List<string> Log = new();
        public int WarningSaves;
        public DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        public Func<IDualSenseDevice> Open = () => throw new UnauthorizedAccessException();
        public Action RatesChanged = () => { };
        public ControllerMonitor Monitor;

        public Harness(LearnedRates? rates = null)
        {
            var session = new ControllerSession(new BatteryEstimator(rates ?? LearnedRates.None), new LowBatteryWarnings(), () => new AppSettings());
            Monitor = new ControllerMonitor(session, a => a(), u => Updates.Add(u), () => RatesChanged(), () => WarningSaves++,
                find: () => new[] { Info }, open: _ => Open(), now: () => Now, interval: TimeSpan.FromMilliseconds(20), log: Log.Add);
        }
    }

    [Fact]
    public void RatesSaveThrows_UpdateStillPosted_AndDeviceKept()
    {
        int opens = 0;
        byte level = 0x07;
        var h = new Harness { RatesChanged = () => throw new IOException("file locked") };
        h.Open = () => { opens++; return new FakeDevice(() => UsbReport(level)); };

        h.Monitor.TickOnce();                       // level 7
        level = 0x06; h.Now += TimeSpan.FromMinutes(1); h.Monitor.TickOnce();
        for (int i = 0; i < 40; i++) { h.Now += TimeSpan.FromMinutes(1); h.Monitor.TickOnce(); }
        level = 0x05; h.Now += TimeSpan.FromMinutes(1);
        int before = h.Updates.Count;
        h.Monitor.TickOnce();                       // learns a 41-minute step; saving it throws

        Assert.Equal(before + 1, h.Updates.Count);
        Assert.Equal("55%", h.Updates[^1].Status.Battery.Text);   // just entered level 5: upper half
        Assert.Equal(1, opens);
    }

    [Fact]
    public void UnexpectedErrorInTick_PostsNotConnected()
    {
        var h = new Harness();
        h.Open = () => new FakeDevice(() => throw new InvalidOperationException("boom"));
        h.Monitor.TickOnce();
        Assert.Equal(ConnectionKind.None, h.Updates[^1].Status.Connection);
    }

    [Fact]
    public void RepeatedOpenFailure_IsLoggedOnce()
    {
        var h = new Harness();   // Open throws UnauthorizedAccessException every time
        for (int i = 0; i < 3; i++) h.Monitor.TickOnce();
        Assert.Single(h.Log, l => l.Contains("could not open"));
    }

    [Fact]
    public void WarningsChanged_IsSaved()
    {
        var h = new Harness();
        h.Open = () => new FakeDevice(() => UsbReport(0x02));
        h.Monitor.TickOnce();
        h.Monitor.TickOnce();
        Assert.Equal(1, h.WarningSaves);
    }

    [Fact]
    public void Dispose_WhileAReadIsStuck_DoesNotThrowLater()
    {
        var h = new Harness();
        Exception? crash = null;
        var stuck = new ManualResetEventSlim(false);
        h.Open = () => new FakeDevice(() => { stuck.Set(); Thread.Sleep(4000); return null; });
        h.Monitor.OnThreadError = e => crash = e;

        h.Monitor.Start();
        Assert.True(stuck.Wait(2000));
        h.Monitor.Dispose();                        // gives up waiting after its join timeout
        Thread.Sleep(2500);                         // let the stuck read finish and the loop wake up

        Assert.Null(crash);
    }
}
