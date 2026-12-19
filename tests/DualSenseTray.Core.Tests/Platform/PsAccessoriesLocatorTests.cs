using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class PsAccessoriesLocatorTests
{
    private const string Default = @"C:\Program Files\Sony\PlayStationAccessories\PlayStationAccessories.exe";
    private static readonly string[] Roots = { @"C:\Program Files", @"C:\Program Files (x86)" };

    private static Func<string, bool> Existing(params string[] files) =>
        path => files.Contains(path, StringComparer.OrdinalIgnoreCase);

    private static string? Find(IEnumerable<InstalledProgram> entries, Func<string, bool> exists) =>
        PsAccessoriesLocator.Find(entries, exists, Default, Roots);

    [Fact]
    public void FromInstalledProgramsList_UnderProgramFiles()
    {
        var entries = new[]
        {
            new InstalledProgram("Steam", @"C:\Program Files (x86)\Steam"),
            new InstalledProgram("PlayStation\u00AE Accessories", @"C:\Program Files (x86)\Sony\PSA\"),
        };
        Assert.Equal(@"C:\Program Files (x86)\Sony\PSA\PlayStationAccessories.exe",
            Find(entries, Existing(@"C:\Program Files (x86)\Sony\PSA\PlayStationAccessories.exe")));
    }

    [Fact]
    public void FallsBackToSonysUsualFolder() =>
        Assert.Equal(Default, Find(Array.Empty<InstalledProgram>(), Existing(Default)));

    [Fact]
    public void ListedButExeMissing_FallsBack() =>
        Assert.Equal(Default, Find(new[] { new InstalledProgram("PlayStation Accessories", @"C:\Program Files\Gone\") }, Existing(Default)));

    [Fact]
    public void NotInstalled_IsNull() =>
        Assert.Null(Find(new[] { new InstalledProgram("PlayStation Accessories", null), new InstalledProgram(null, @"C:\X") }, Existing()));

    [Theory]
    [InlineData(@"C:\Users\x\AppData\Local\Evil\")]          // user-writable: anything could sit there
    [InlineData(@"C:\Program Files Evil\")]                  // a look-alike of a trusted folder
    [InlineData(@"Sony\PSA")]                                // not rooted
    public void UntrustedLocations_AreIgnored(string location)
    {
        string exe = Path.Combine(location, PsAccessoriesLocator.ExeName);
        Assert.Null(Find(new[] { new InstalledProgram("PlayStation Accessories", location) }, Existing(exe)));
    }

    [Fact]
    public void NetworkPaths_AreNeverEvenChecked()
    {
        var checkedPaths = new List<string>();
        Find(new[] { new InstalledProgram("PlayStation Accessories", @"\\attacker\share\PSA\") }, p => { checkedPaths.Add(p); return true; });
        Assert.DoesNotContain(checkedPaths, p => p.StartsWith(@"\\"));   // checking would send the user's Windows login to that server
    }
}
