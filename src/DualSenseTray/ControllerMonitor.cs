using System.IO;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Session;
using DualSenseTray.Core.Status;
using DualSenseTray.Hid;
using DualSenseTray.Platform;

namespace DualSenseTray;

/// <summary>
/// Background loop: every 2 s (or at once after a device arrives or leaves) finds the DualSense, ticks the
/// session and posts the result to the UI thread.
/// </summary>
public sealed class ControllerMonitor : IDisposable
{
    private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(3);

    private readonly ControllerSession _session;
    private readonly Action<Action> _post;
    private readonly Action<SessionUpdate> _onUpdate;
    private readonly Action _onRatesChanged, _onWarningsChanged;
    private readonly Func<IReadOnlyList<HidDeviceInfo>> _find;
    private readonly Func<HidDeviceInfo, IDualSenseDevice> _open;
    private readonly Func<DateTimeOffset> _now;
    private readonly TimeSpan _interval;
    private readonly Action<string> _log;
    private readonly ChangeFilter _logFilter = new();
    private readonly AutoResetEvent _wake = new(false);
    private int _cleanedUp;
    private volatile bool _stopping;
    private volatile bool _rescan = true;
    private Thread? _thread;
    private IDualSenseDevice? _device;
    private ConnectionKind _lastConnection = ConnectionKind.None;

    /// <param name="post">Runs an action on the UI thread.</param>
    /// <param name="find">Device discovery (defaults to the real HID enumeration); injectable for tests.</param>
    /// <param name="open">Opens a device (defaults to <see cref="HidDevice.Open"/>).</param>
    public ControllerMonitor(ControllerSession session, Action<Action> post, Action<SessionUpdate> onUpdate,
        Action onRatesChanged, Action onWarningsChanged,
        Func<IReadOnlyList<HidDeviceInfo>>? find = null, Func<HidDeviceInfo, IDualSenseDevice>? open = null,
        Func<DateTimeOffset>? now = null, TimeSpan? interval = null, Action<string>? log = null)
    {
        _session = session;
        _post = post;
        _onUpdate = onUpdate;
        _onRatesChanged = onRatesChanged;
        _onWarningsChanged = onWarningsChanged;
        _find = find ?? HidEnumerator.FindDualSenses;
        _open = open ?? (info => HidDevice.Open(info));
        _now = now ?? (() => DateTimeOffset.Now);
        _interval = interval ?? TimeSpan.FromSeconds(2);
        _log = log ?? AppLog.Write;
    }

    /// <summary>Called if the loop itself dies (it shouldn't); for diagnostics and tests.</summary>
    public Action<Exception>? OnThreadError { get; set; }

    public void Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "DualSense monitor" };
        _thread.Start();
    }

    /// <summary>A HID device arrived or left: look again now.</summary>
    public void Wake()
    {
        _rescan = true;
        try { _wake.Set(); }
        catch (ObjectDisposedException) { }
    }

    /// <summary>
    /// Stops the loop. If a device call is stuck past the join timeout, the loop cleans up after itself when it
    /// returns, so nothing is disposed underneath it.
    /// </summary>
    public void Dispose()
    {
        _stopping = true;
        try { _wake.Set(); }
        catch (ObjectDisposedException) { }
        if (_thread is null) CleanUp();
        else _thread.Join(JoinTimeout);
    }

    /// <summary>One pass of the loop: find/open the device, tick the session, post the result, save what changed.</summary>
    public void TickOnce()
    {
        SessionUpdate update;
        try
        {
            if (_device is null || _rescan) Rescan();
            update = _session.Tick(_device, _now());
        }
        catch (Exception e)
        {
            Log("monitor error: " + e.Message);
            DropDevice();
            update = _session.Tick(null, _now());   // tells the session it's gone; reports Not connected
        }

        if (update.DeviceLost) DropDevice();
        LogConnection(update.Status);
        if (!_stopping) _post(() => _onUpdate(update));
        if (update.RatesChanged) Try(_onRatesChanged, "could not save learned battery timings");
        if (update.WarningsChanged) Try(_onWarningsChanged, "could not save warning state");
    }

    private void Run()
    {
        try
        {
            while (!_stopping)
            {
                TickOnce();
                if (!_stopping) _wake.WaitOne(_interval);
            }
        }
        catch (Exception e)
        {
            OnThreadError?.Invoke(e);
            AppLog.Write("monitor loop stopped: " + e);
        }
        finally
        {
            CleanUp();
        }
    }

    private void Rescan()
    {
        _rescan = false;
        var best = DeviceIdentity.Choose(_find(), d => d.Transport);
        if (best is null)
        {
            DropDevice();
            return;
        }
        if (_device?.Id == best.Path) return;
        DropDevice();
        _device = ControllerSession.TryOpen(() => _open(best));
        if (_device is null) Log($"could not open {best.Transport} controller (in use by another program?)");
    }

    private void DropDevice()
    {
        _device?.Dispose();
        _device = null;
    }

    private void CleanUp()
    {
        if (Interlocked.Exchange(ref _cleanedUp, 1) != 0) return;
        DropDevice();
        _wake.Dispose();
    }

    private void Try(Action action, string failure)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log($"{failure}: {e.Message}"); }
    }

    private void Log(string message)
    {
        if (_logFilter.IsNew(message)) _log(message);
    }

    private void LogConnection(ControllerStatus s)
    {
        if (s.Connection == _lastConnection) return;
        _lastConnection = s.Connection;
        Log(s.Connection == ConnectionKind.None ? "controller not connected" : $"controller connected over {s.Connection}");
    }
}
