using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DualSenseTray.Platform;

/// <summary>
/// Windows DLLs this app calls into, always loaded from System32 by full path - never from the app's own folder,
/// where a planted copy (say, a hid.dll dropped beside a downloaded release) would otherwise be picked first.
/// </summary>
public static class NativeLibraries
{
    private static readonly HashSet<string> SystemDlls = new(StringComparer.OrdinalIgnoreCase)
    {
        "hid.dll", "setupapi.dll", "cfgmgr32.dll", "shcore.dll", "user32.dll", "gdi32.dll", "shell32.dll", "kernel32.dll",
    };

    public static string SystemPathFor(string libraryName) =>
        Path.Combine(Environment.SystemDirectory, libraryName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? libraryName : libraryName + ".dll");

#pragma warning disable CA2255 // Runs before any P/Invoke in this assembly, including from tests: that's the point.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register() => NativeLibrary.SetDllImportResolver(typeof(NativeLibraries).Assembly, Resolve);

    private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        string path = SystemPathFor(libraryName);
        return SystemDlls.Contains(Path.GetFileName(path)) ? NativeLibrary.Load(path) : IntPtr.Zero;
    }
}
