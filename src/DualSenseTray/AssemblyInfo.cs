using System.Runtime.InteropServices;
using System.Windows;

[assembly:ThemeInfo(
    ResourceDictionaryLocation.None,            //where theme specific resource dictionaries are located
                                                //(used if a resource is not found in the page,
                                                // or application resource dictionaries)
    ResourceDictionaryLocation.SourceAssembly   //where the generic resource dictionary is located
                                                //(used if a resource is not found in the page,
                                                // app, or any theme specific resource dictionaries)
)]

// Windows DLLs come from System32 only (see Platform/NativeLibraries.cs).
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
