using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using DualSenseTray.Hid;
using DualSenseTray.Platform;

namespace DualSenseTray.Tests.Platform;

public class NativeLibrariesTests
{
    [Fact]
    public void SystemDllsResolveToSystem32()
    {
        Assert.Equal(Path.Combine(Environment.SystemDirectory, "hid.dll"), NativeLibraries.SystemPathFor("hid.dll"));
        Assert.Equal(Path.Combine(Environment.SystemDirectory, "user32.dll"), NativeLibraries.SystemPathFor("user32"));
    }

    [Fact]
    public void AssemblyDeclaresSystem32Only()
    {
        var attr = typeof(HidDevice).Assembly.GetCustomAttribute<DefaultDllImportSearchPathsAttribute>();
        Assert.Equal(DllImportSearchPath.System32, attr?.Paths);
    }

    /// <summary>A decoy hid.dll next to the app (e.g. dropped into Downloads beside a release zip) must not be loaded.</summary>
    [Fact]
    public void PlantedHidDll_IsIgnored()
    {
        string planted = Path.Combine(AppContext.BaseDirectory, "hid.dll");
        File.Copy(Path.Combine(Environment.SystemDirectory, "version.dll"), planted, overwrite: true);   // a real DLL without hid's exports
        try
        {
            var ex = Record.Exception(() => HidEnumerator.FindDualSenses());
            Assert.Null(ex);   // with the decoy loaded this would be EntryPointNotFoundException
        }
        finally
        {
            try { File.Delete(planted); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
