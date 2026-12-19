using System.Reflection;
using System.Runtime.InteropServices;
using DualSenseTray.Hid;

namespace DualSenseTray.Tests.Platform;

public class NativeSignatureTests
{
    [Fact]
    public void HidD_BooleanReturns_AreMarshalledAsOneByte()
    {
        var native = typeof(HidDevice).Assembly.GetType("DualSenseTray.Interop.NativeHid", throwOnError: true)!;
        var hidD = native.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m => m.Name.StartsWith("HidD_") && m.ReturnType == typeof(bool)).ToList();
        Assert.NotEmpty(hidD);

        foreach (var m in hidD)
        {
            var marshal = m.ReturnParameter.GetCustomAttribute<MarshalAsAttribute>();
            Assert.True(marshal?.Value == UnmanagedType.U1, $"{m.Name} returns a 1-byte BOOLEAN but isn't marshalled as U1");
        }
    }
}
