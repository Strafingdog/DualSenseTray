namespace DualSenseTray.Platform;

/// <summary>
/// Lets another process ask the running copy to exit cleanly (removing its tray icon), e.g. the install script
/// running "DualSenseTray.exe --exit" before replacing files.
/// </summary>
public static class ExitSignal
{
    public const string Name = @"Local\DualSenseTray.Exit";

    /// <summary>Signals the running copy. False if none is listening.</summary>
    public static bool Send(string name = Name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var handle)) return false;
        using (handle) handle.Set();
        return true;
    }

    /// <summary>Calls <paramref name="onSignal"/> (on a thread-pool thread) when signalled. Dispose to stop listening.</summary>
    public static IDisposable Listen(string name, Action onSignal)
    {
        var handle = new EventWaitHandle(false, EventResetMode.AutoReset, name);
        var registration = ThreadPool.RegisterWaitForSingleObject(handle, (_, _) => onSignal(), null, Timeout.Infinite, executeOnlyOnce: true);
        return new Listener(handle, registration);
    }

    private sealed class Listener(EventWaitHandle handle, RegisteredWaitHandle registration) : IDisposable
    {
        public void Dispose()
        {
            registration.Unregister(null);
            handle.Dispose();
        }
    }
}
