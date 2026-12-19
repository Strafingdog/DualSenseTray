using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Protocol;

public class DeviceIdentityTests
{
    [Theory]
    [InlineData(0x054C, 0x0CE6, true)]   // DualSense
    [InlineData(0x054C, 0x0DF2, true)]   // DualSense Edge
    [InlineData(0x054C, 0x09CC, false)]  // DualShock 4
    [InlineData(0x045E, 0x0CE6, false)]  // wrong vendor
    public void IsDualSense_MatchesSonyDualSenseIds(int vid, int pid, bool expected)
    {
        Assert.Equal(expected, DeviceIdentity.IsDualSense((ushort)vid, (ushort)pid));
    }

    [Fact]
    public void TransportFromPath_UsbPath_IsUsb()
    {
        Assert.Equal(Transport.Usb, DeviceIdentity.TransportFromPath(
            @"\\?\HID#VID_054C&PID_0CE6&MI_03#A&9C8D7E6F&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}"));
    }

    [Fact]
    public void TransportFromPath_BluetoothHidServicePath_IsBluetooth()
    {
        Assert.Equal(Transport.Bluetooth, DeviceIdentity.TransportFromPath(
            @"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_vid&0002054c_pid&0ce6#9&1a2b3c4d&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}"));
    }

    [Fact]
    public void TransportFromPath_UpperCaseBluetoothPath_IsBluetooth()
    {
        Assert.Equal(Transport.Bluetooth, DeviceIdentity.TransportFromPath(
            @"\\?\HID#{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&0CE6#C&5E6F7A8B&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}"));
    }

    [Theory]
    [InlineData(@"\\?\HID#VID_054C&PID_0CE6&MI_03#A&9C8D7E6F&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}", true)]
    [InlineData(@"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_vid&0002054c_pid&0ce6#9&1a2b3c4d&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}", true)]
    [InlineData(@"\\?\HID#VID_046D&PID_C52B&MI_02&Col01#8&1234&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}", false)]
    public void MightBeSonyPath_SkipsOtherVendorsBeforeOpening(string path, bool expected) =>
        Assert.Equal(expected, DeviceIdentity.MightBeSonyPath(path));

    [Theory]
    [InlineData(64, 64, true)]     // USB
    [InlineData(78, 547, true)]    // Bluetooth
    [InlineData(64, 0, false)]     // a device faking the ids but with no feature reports
    [InlineData(10, 64, false)]
    public void HasPlausibleReportSizes(int input, int feature, bool expected) =>
        Assert.Equal(expected, DeviceIdentity.HasPlausibleReportSizes(input, feature));

    private sealed record Dev(string Name, Transport Transport);

    [Fact]
    public void Choose_PrefersUsb_WhateverTheOrder()
    {
        var bt = new Dev("bt", Transport.Bluetooth);
        var usb = new Dev("usb", Transport.Usb);

        Assert.Same(usb, DeviceIdentity.Choose(new[] { bt, usb }, d => d.Transport));
        Assert.Same(usb, DeviceIdentity.Choose(new[] { usb, bt }, d => d.Transport));
    }

    [Fact]
    public void Choose_BluetoothAlone_IsChosen()
    {
        var bt = new Dev("bt", Transport.Bluetooth);
        Assert.Same(bt, DeviceIdentity.Choose(new[] { bt }, d => d.Transport));
    }

    [Fact]
    public void Choose_Empty_ReturnsDefault()
    {
        Assert.Null(DeviceIdentity.Choose(Array.Empty<Dev>(), d => d.Transport));
    }
}
