using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Session;

/// <summary>An open DualSense, as the session sees it. The app's HID layer implements it.</summary>
public interface IDualSenseDevice : IDisposable
{
    string Id { get; }
    Transport Transport { get; }

    /// <summary>For Bluetooth, the BTHENUM instance id (it carries the controller's address).</summary>
    string? ParentInstanceId { get; }

    /// <summary>Discards queued reports and returns the next one; null on timeout. Throws IOException when the device is gone.</summary>
    byte[]? ReadLatest(TimeSpan timeout);

    /// <summary>Reads a feature report using the device's own feature-report length; null on failure.</summary>
    byte[]? GetFeature(byte reportId);
}
