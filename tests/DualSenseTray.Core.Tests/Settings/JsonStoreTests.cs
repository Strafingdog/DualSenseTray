using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Settings;

namespace DualSenseTray.Core.Tests.Settings;

public sealed class JsonStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "DualSenseTrayTests", Guid.NewGuid().ToString("N"));
    private string PathFor(string name) => Path.Combine(_dir, name);

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Defaults_WarnAndStartupAndBluetoothAllOn()
    {
        var s = new AppSettings();
        Assert.True(s.WarnLowBattery);
        Assert.True(s.StartWithWindows);
        Assert.True(s.ReadBatteryOverBluetooth);
    }

    [Fact]
    public void Load_Missing_ReturnsDefaults()
    {
        var defaults = new AppSettings();
        Assert.Equal(defaults, new JsonStore<AppSettings>(PathFor("settings.json"), defaults).Load());
    }

    [Fact]
    public void SaveThenLoad_RoundTrips_Settings()
    {
        var store = new JsonStore<AppSettings>(PathFor("settings.json"), new AppSettings());
        var changed = new AppSettings { WarnLowBattery = false, StartWithWindows = false, ReadBatteryOverBluetooth = false };

        store.Save(changed);

        Assert.Equal(changed, store.Load());
    }

    [Fact]
    public void SaveThenLoad_RoundTrips_LearnedRates()
    {
        var store = new JsonStore<LearnedRates>(PathFor("learned.json"), LearnedRates.None);
        var rates = new LearnedRates(TimeSpan.FromMinutes(40), TimeSpan.FromMinutes(20));

        store.Save(rates);

        Assert.Equal(rates, store.Load());
    }

    [Fact]
    public void Load_CorruptFile_ReturnsDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(PathFor("settings.json"), "{not json");
        var defaults = new AppSettings();

        Assert.Equal(defaults, new JsonStore<AppSettings>(PathFor("settings.json"), defaults).Load());
    }

    [Fact]
    public void Load_PartialJson_KeepsOtherDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(PathFor("settings.json"), """{"WarnLowBattery":false}""");

        var s = new JsonStore<AppSettings>(PathFor("settings.json"), new AppSettings()).Load();

        Assert.False(s.WarnLowBattery);
        Assert.True(s.StartWithWindows);
        Assert.True(s.ReadBatteryOverBluetooth);
    }

    [Fact]
    public void TrySave_UnwritablePath_ReturnsFalse_NoThrow()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(PathFor("blocker"), "a file where a folder should be");
        var store = new JsonStore<AppSettings>(Path.Combine(PathFor("blocker"), "settings.json"), new AppSettings());

        Assert.False(store.TrySave(new AppSettings()));
    }

    [Fact]
    public void TrySave_Writable_ReturnsTrue()
    {
        var store = new JsonStore<AppSettings>(PathFor("settings.json"), new AppSettings());
        Assert.True(store.TrySave(new AppSettings { WarnLowBattery = false }));
        Assert.False(store.Load().WarnLowBattery);
    }

    [Fact]
    public void Save_LeavesNoTempFile()
    {
        var store = new JsonStore<AppSettings>(PathFor("settings.json"), new AppSettings());
        store.Save(new AppSettings());
        Assert.True(File.Exists(PathFor("settings.json")));
        Assert.False(File.Exists(PathFor("settings.json") + ".tmp"));
    }
}
