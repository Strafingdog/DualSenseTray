using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Session;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Core.Tests.Session;

public class ControllerSessionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static TimeSpan M(double m) => TimeSpan.FromMinutes(m);

    private static ControllerSession NewSession(AppSettings? settings = null, LearnedRates? rates = null)
    {
        var s = settings ?? new AppSettings();
        return new ControllerSession(new BatteryEstimator(rates ?? LearnedRates.None), new LowBatteryWarnings(), () => s);
    }

    private static readonly AppSettings BluetoothOff = new() { ReadBatteryOverBluetooth = false };

    [Fact]
    public void Usb_Fixture_FullStatus()
    {
        var session = NewSession();
        var dev = FakeDevice.Usb().Reads(Fixtures.UsbReport, Fixtures.UsbReport);

        session.Tick(dev, T0);
        var s = session.Tick(dev, T0 + TimeSpan.FromSeconds(2)).Status;

        Assert.Equal(ConnectionKind.Usb, s.Connection);
        Assert.True(s.BatteryKnown);
        Assert.Equal("60%", s.Battery.Text);
        Assert.Equal(ChargeState.Charging, s.Charge);
        Assert.Equal(0x0641, s.Firmware!.UpdateVersion);
        Assert.Equal("12:34:56:78:9A:BC", s.Address);
        Assert.Equal(new byte[] { 0x20, 0x09 }, dev.FeatureCalls);
    }

    [Fact]
    public void Bluetooth_Simple_SettingOff_NeverTouchesDevice()
    {
        var session = NewSession(BluetoothOff);
        var dev = FakeDevice.Bluetooth().Reads(Fixtures.BtSimpleReport, Fixtures.BtSimpleReport, Fixtures.BtSimpleReport);

        ControllerStatus s = ControllerStatus.NotConnected;
        for (int i = 0; i < 3; i++) s = session.Tick(dev, T0 + TimeSpan.FromSeconds(2 * i)).Status;

        Assert.Empty(dev.FeatureCalls);
        Assert.Equal(ConnectionKind.Bluetooth, s.Connection);
        Assert.False(s.BatteryKnown);
        Assert.Equal("12:34:56:78:9A:BC", s.Address);
    }

    [Fact]
    public void Bluetooth_Simple_SettingOn_RequestsFullModeOnce()
    {
        var session = NewSession(new AppSettings { ReadBatteryOverBluetooth = true });
        var dev = FakeDevice.Bluetooth().Reads(Fixtures.BtSimpleReport, Fixtures.BtSimpleReport, Fixtures.BtSimpleReport);

        for (int i = 0; i < 3; i++) session.Tick(dev, T0 + TimeSpan.FromSeconds(2 * i));

        Assert.Equal(1, dev.FeatureCalls.Count(id => id == 0x05));
    }

    [Fact]
    public void Bluetooth_FullModeRequestFails_RetriesUpTo3Times()
    {
        var session = NewSession(new AppSettings { ReadBatteryOverBluetooth = true });
        var dev = FakeDevice.Bluetooth();
        dev.Features.Remove(0x05);   // GET_REPORT 0x05 fails
        for (int i = 0; i < 6; i++) { dev.Reads(Fixtures.BtSimpleReport); session.Tick(dev, T0 + TimeSpan.FromSeconds(2 * i)); }

        Assert.Equal(3, dev.FeatureCalls.Count(id => id == 0x05));
    }

    [Fact]
    public void Status_CarriesBluetoothSetting()
    {
        var on = NewSession(new AppSettings { ReadBatteryOverBluetooth = true });
        Assert.True(on.Tick(FakeDevice.Bluetooth().Reads(Fixtures.BtSimpleReport), T0).Status.BluetoothReadOn);
        var off = NewSession(BluetoothOff);
        Assert.False(off.Tick(FakeDevice.Bluetooth().Reads(Fixtures.BtSimpleReport), T0).Status.BluetoothReadOn);
    }

    [Fact]
    public void Bluetooth_TurningSettingBackOn_TriesAgain()
    {
        var settings = new AppSettings { ReadBatteryOverBluetooth = true };
        var session = new ControllerSession(new BatteryEstimator(LearnedRates.None), new LowBatteryWarnings(), () => settings);
        var dev = FakeDevice.Bluetooth();
        dev.Features.Remove(0x05);
        for (int i = 0; i < 4; i++) { dev.Reads(Fixtures.BtSimpleReport); session.Tick(dev, T0 + TimeSpan.FromSeconds(2 * i)); }

        settings = new AppSettings { ReadBatteryOverBluetooth = false };
        dev.Reads(Fixtures.BtSimpleReport); session.Tick(dev, T0 + TimeSpan.FromSeconds(10));
        settings = new AppSettings { ReadBatteryOverBluetooth = true };
        dev.Reads(Fixtures.BtSimpleReport); session.Tick(dev, T0 + TimeSpan.FromSeconds(12));

        Assert.Equal(4, dev.FeatureCalls.Count(id => id == 0x05));
    }

    [Fact]
    public void Bluetooth_Full_SettingOff_ReadsBattery_NoSwitch()
    {
        var session = NewSession(BluetoothOff);
        var full = Fixtures.BluetoothFullFrom(Fixtures.UsbReport);
        var dev = FakeDevice.Bluetooth().Reads(full, full);

        session.Tick(dev, T0);
        var s = session.Tick(dev, T0 + TimeSpan.FromSeconds(2)).Status;

        Assert.True(s.BatteryKnown);
        Assert.Equal("60%", s.Battery.Text);
        Assert.DoesNotContain((byte)0x05, dev.FeatureCalls);
        Assert.Equal(1, dev.FeatureCalls.Count(id => id == 0x20));
        Assert.Equal("12:34:56:78:9A:BC", s.Address);
    }

    [Fact]
    public void Timeout_OnBluetooth_KeepsConnected()
    {
        var session = NewSession(BluetoothOff);
        var dev = FakeDevice.Bluetooth().Reads(Fixtures.BtSimpleReport).Timeout();

        session.Tick(dev, T0);
        var u = session.Tick(dev, T0 + TimeSpan.FromSeconds(2));

        Assert.False(u.DeviceLost);
        Assert.Equal(ConnectionKind.Bluetooth, u.Status.Connection);
        Assert.False(u.Status.BatteryKnown);
    }

    [Fact]
    public void ReadFails_MarksDeviceLost()
    {
        var session = NewSession();
        var dev = FakeDevice.Usb().Reads(Fixtures.UsbReport).Fails();

        session.Tick(dev, T0);
        var u = session.Tick(dev, T0 + TimeSpan.FromSeconds(2));

        Assert.True(u.DeviceLost);
        Assert.Equal(ConnectionKind.None, u.Status.Connection);
    }

    [Fact]
    public void Reconnect_ShowsLowerFigure()
    {
        var session = NewSession(rates: new LearnedRates(M(40), null));
        var dev = FakeDevice.Usb().Reads(FakeDevice.UsbStatus(0x06), FakeDevice.UsbStatus(0x05));
        session.Tick(dev, T0);
        Assert.Equal("55%", session.Tick(dev, T0 + M(1)).Status.Battery.Text);   // entered level 5: upper half

        session.Tick(null, T0 + M(2));
        var again = FakeDevice.Usb().Reads(FakeDevice.UsbStatus(0x05));
        var s = session.Tick(again, T0 + M(3)).Status;

        Assert.Equal("50%", s.Battery.Text);
    }

    [Fact]
    public void Warning_RespectsSetting()
    {
        var on = NewSession(new AppSettings { WarnLowBattery = true });
        Assert.Equal(20, on.Tick(FakeDevice.Usb().Reads(FakeDevice.UsbStatus(0x02)), T0).WarnAt);

        var off = NewSession(new AppSettings { WarnLowBattery = false });
        Assert.Null(off.Tick(FakeDevice.Usb().Reads(FakeDevice.UsbStatus(0x02)), T0).WarnAt);
    }

    [Fact]
    public void WarningsChanged_OnlyWhenTheFiredSetChanges()
    {
        var session = NewSession();
        var dev = FakeDevice.Usb().Reads(FakeDevice.UsbStatus(0x02), FakeDevice.UsbStatus(0x02));
        Assert.True(session.Tick(dev, T0).WarningsChanged);
        Assert.False(session.Tick(dev, T0 + TimeSpan.FromSeconds(2)).WarningsChanged);
    }

    [Fact]
    public void NewDeviceId_ResetsInfo()
    {
        var session = NewSession();
        var first = FakeDevice.Usb("usb-1").Reads(Fixtures.UsbReport);
        var second = FakeDevice.Usb("usb-2").Reads(Fixtures.UsbReport);

        session.Tick(first, T0);
        session.Tick(second, T0 + TimeSpan.FromSeconds(2));

        Assert.Contains((byte)0x20, first.FeatureCalls);
        Assert.Contains((byte)0x20, second.FeatureCalls);
    }

    [Fact]
    public void OpenFails_ShowsNotConnected_NoThrow()
    {
        Assert.Null(ControllerSession.TryOpen(() => throw new UnauthorizedAccessException()));
        Assert.Null(ControllerSession.TryOpen(() => throw new IOException()));
        Assert.Equal(ConnectionKind.None, NewSession().Tick(null, T0).Status.Connection);
    }

    [Fact]
    public void Headset_FixtureWithMic_IsPluggedWithMic()
    {
        var s = NewSession().Tick(FakeDevice.Usb().Reads(Fixtures.UsbHeadsetReport), T0).Status;

        Assert.Equal(HeadsetState.PluggedWithMic, s.Headset);
        Assert.Equal(7, s.Level);
        Assert.Equal(ChargeState.Charging, s.Charge);
    }

    [Fact]
    public void Headset_NothingPluggedOnUsb_IsNothing() =>
        Assert.Equal(HeadsetState.Nothing, NewSession().Tick(FakeDevice.Usb().Reads(Fixtures.UsbReport), T0).Status.Headset);

    [Fact]
    public void Headset_BluetoothSimple_IsUnknown() =>
        Assert.Equal(HeadsetState.Unknown,
            NewSession(BluetoothOff).Tick(FakeDevice.Bluetooth().Reads(Fixtures.BtSimpleReport), T0).Status.Headset);

    [Fact]
    public void RatesChanged_ReportedWhenAStepIsLearned()
    {
        var session = NewSession();
        var dev = FakeDevice.Usb();
        dev.Reads(FakeDevice.UsbStatus(0x07), FakeDevice.UsbStatus(0x06));
        session.Tick(dev, T0);
        session.Tick(dev, T0 + M(1));
        for (int i = 2; i <= 40; i++) { dev.Reads(FakeDevice.UsbStatus(0x06)); session.Tick(dev, T0 + M(i)); }
        dev.Reads(FakeDevice.UsbStatus(0x05));

        Assert.True(session.Tick(dev, T0 + M(41)).RatesChanged);
    }
}
