using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Core.Session;

public sealed record SessionUpdate(ControllerStatus Status, int? WarnAt, bool RatesChanged, bool DeviceLost)
{
    /// <summary>The set of already-announced warnings changed (fired or reset by charging): save it.</summary>
    public bool WarningsChanged { get; init; }
}

/// <summary>Per-tick decisions: read the controller, apply the Bluetooth rules, feed the estimator and warnings.</summary>
public sealed class ControllerSession(BatteryEstimator estimator, LowBatteryWarnings warnings, Func<AppSettings> settings)
{
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(1);

    private string? _deviceId;
    private bool _connected;
    private ReportMode? _lastMode;
    private const int MaxFullModeAttempts = 3;
    private bool _fullModeDone, _infoRead, _bluetoothSettingWasOn;
    private int _fullModeAttempts;
    private FirmwareInfo? _firmware;
    private string? _address;
    private HeadsetState _headset = HeadsetState.Unknown;

    /// <summary>Opens a device, or returns null if another program or a vanished device refuses it.</summary>
    public static IDualSenseDevice? TryOpen(Func<IDualSenseDevice> open)
    {
        try { return open(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public SessionUpdate Tick(IDualSenseDevice? device, DateTimeOffset now)
    {
        if (device is null)
        {
            Lose();
            return new SessionUpdate(ControllerStatus.NotConnected, null, false, false);
        }

        if (device.Id != _deviceId)
        {
            ResetConnection();
            _deviceId = device.Id;
        }
        _connected = true;

        byte[]? report;
        try { report = device.ReadLatest(ReadTimeout); }
        catch (IOException)
        {
            Lose();
            return new SessionUpdate(ControllerStatus.NotConnected, null, false, true);
        }

        bool ratesChanged = false;
        if (report is not null && DualSenseReport.Parse(report, device.Transport) is { } reading)
        {
            _lastMode = reading.Mode;
            if (reading is { Mode: ReportMode.Full, Level: int level, Charge: { } charge })
            {
                ratesChanged = estimator.Observe(level, charge, now);
                _headset = HeadsetDecoder.FromFlags(reading.JackFlags);
            }
        }

        var current = settings();
        if (current.ReadBatteryOverBluetooth && !_bluetoothSettingWasOn)
        {
            _fullModeAttempts = 0;   // switching the setting (back) on gets fresh attempts
            _fullModeDone = false;
        }
        _bluetoothSettingWasOn = current.ReadBatteryOverBluetooth;

        bool giveUp = _fullModeDone || _fullModeAttempts >= MaxFullModeAttempts;
        if (BluetoothPolicy.ShouldRequestFullMode(device.Transport, _lastMode, current.ReadBatteryOverBluetooth, giveUp))
        {
            _fullModeAttempts++;
            if (device.GetFeature(0x05) is not null) _fullModeDone = true;
        }

        if (device.Transport == Transport.Bluetooth && _address is null && device.ParentInstanceId is { } parent)
            _address = BluetoothAddress.FromInstanceId(parent);

        if (!_infoRead && BluetoothPolicy.MayReadInfoReports(device.Transport, _lastMode))
        {
            if (device.GetFeature(0x20) is { } f20) _firmware = FirmwareInfo.Parse(f20);
            if (_address is null && device.GetFeature(0x09) is { } f09) _address = BluetoothAddress.FromPairingReport(f09);
            _infoRead = true;
        }

        bool known = _lastMode == ReportMode.Full;
        var display = known ? estimator.Display(now) : default;
        var chargeState = estimator.Charge ?? ChargeState.Discharging;
        var status = new ControllerStatus(
            device.Transport == Transport.Bluetooth ? ConnectionKind.Bluetooth : ConnectionKind.Usb,
            known, display, known ? estimator.Level ?? 0 : 0, chargeState,
            known ? estimator.TimeLeft(now) : null, known ? estimator.TimeToFull(now) : null,
            known ? _headset : HeadsetState.Unknown, _firmware, _address)
        {
            BluetoothReadOn = current.ReadBatteryOverBluetooth,
        };

        int firedBefore = warnings.Fired.Count;
        int? warnAt = known ? warnings.Check(display, chargeState) : null;
        return new SessionUpdate(status, current.WarnLowBattery ? warnAt : null, ratesChanged, false)
        {
            WarningsChanged = warnings.Fired.Count != firedBefore,
        };
    }

    private void Lose()
    {
        if (_connected) estimator.Disconnected();
        _connected = false;
        _deviceId = null;
        ResetConnection();
    }

    private void ResetConnection()
    {
        _lastMode = null;
        _fullModeDone = false;
        _fullModeAttempts = 0;
        _infoRead = false;
        _firmware = null;
        _address = null;
        _headset = HeadsetState.Unknown;
    }
}
