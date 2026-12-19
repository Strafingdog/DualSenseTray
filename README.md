# DualSense Tray

See your PlayStation DualSense controller's battery at a glance in the Windows taskbar, over a USB cable or Bluetooth.

The tray icon is a small controller that fills up like a battery: blue when healthy, amber at 20%, red at 10%, with a lightning bolt while charging. Hover over it for the exact percentage and time left, click it for the details, right-click for the menu. It follows Windows' light and dark mode.

*Not affiliated with or endorsed by Sony Interactive Entertainment. See [Trademarks](#trademarks).*

## Features

- Battery in 5% steps. The controller itself only reports 10% steps; the halfway points are estimated from how long a step takes on your controller.
- Time left on battery, and time to full while charging, learned from your own controller.
- Low-battery notifications at 20%, 10% and 5%, once each per discharge.
- Works over USB and Bluetooth, and notices plugging, unplugging and power-off within a few seconds.
- Also on your other screens, for when a full-screen game covers the main taskbar: an icon on every extra taskbar (Windows only puts tray icons on the main one), and an optional floating battery badge you can drag anywhere. Low-battery warnings make it pulse, even when Windows is holding back notifications for your game. Both are switched on or off in the panel.
- A panel with the controller reading, connection, headset jack, firmware version and Bluetooth address.
- Opens Sony's PlayStation Accessories app for firmware updates, and says so plainly if it isn't installed.
- Starts with Windows (can be turned off). Light on resources: about 0.1% CPU and 20 MB of memory.

## Requirements

- Windows 10 or 11 (64-bit).
- The [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (or the .NET 10 SDK, to build from source).
- A DualSense controller. The DualSense Edge uses the same protocol and should work, but hasn't been tested.

## Install from source

```powershell
git clone https://github.com/Strafingdog/DualSenseTray.git
cd DualSenseTray
pwsh -File scripts\install.ps1
```

This builds a release copy into `%LOCALAPPDATA%\Programs\DualSenseTray`, starts it, and shows its icon on the taskbar instead of in the hidden overflow area (add `-NoTaskbarPin` to leave that to Windows). Run the same command again to update.

No administrator rights are needed, and it's better not to use an admin prompt: the app always runs as your normal user, and restarts itself that way if it's ever started as administrator.

## Uninstall

```powershell
pwsh -File scripts\uninstall.ps1            # remove the app and its data
pwsh -File scripts\uninstall.ps1 -KeepSettings
pwsh -File scripts\uninstall.ps1 -WhatIf     # show what would be removed
```

## Bluetooth note

Over Bluetooth, a DualSense only reports its battery after the PC switches it into its full data mode, and it stays in that mode until it's turned off. Steam and many games do the same switch. A few older games that read the controller as a generic joystick (DirectInput) may stop seeing it while it's in that mode; turning the controller off and on resets it.

The app makes this switch only if **Read battery over Bluetooth** is on (the default). Turn it off in the panel if it causes trouble with a game; the app then shows the battery only while something else has switched the controller. The app never sends anything else to the controller: it only reads.

## Privacy

DualSense Tray collects nothing and sends nothing. It has no network code, no telemetry and no third-party services.

It reads the controller's battery, charging state, headset-jack state, firmware version and Bluetooth address, and shows them on screen. It keeps these files on your PC:

| File | Contents |
|---|---|
| `%APPDATA%\DualSenseTray\settings.json` | Your switches, and where you dragged the floating badge. |
| `%APPDATA%\DualSenseTray\learned.json` | How long a 10% battery step takes on your controller (for the estimates). |
| `%APPDATA%\DualSenseTray\warnings.json` | Which low-battery warnings were already shown in the current discharge. |
| `%LOCALAPPDATA%\DualSenseTray\app.log` | Start-ups, connections, disconnections and errors, with times. Trimmed at 256 KB. No controller address, and your user folder is written as `%USERPROFILE%`, so the log is safe to paste into a bug report. |

It also adds a `DualSenseTray` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` for Start with Windows. The uninstall script removes all of it.

## Building and testing

```powershell
dotnet test                                    # all tests (hardware tests need a controller on USB)
dotnet test --filter "Category!=Hardware"      # without a controller
```

The logic lives in `src/DualSenseTray.Core` (no Windows dependencies, fully unit-tested); the Windows parts (HID access, tray icon, windows) live in `src/DualSenseTray`.

## Licence

Copyright 2026 StrafingDog. DualSense Tray is licensed under the [PolyForm Noncommercial License 1.0.0](LICENSE.md); its required notice is in [NOTICE](NOTICE).

- **Free** for personal and other non-commercial use, including by charities, schools and public bodies. You may copy, change and share it for non-commercial purposes, as long as you pass on the licence and the notice.
- **No commercial use.** Selling it, bundling it with a product or service, or using it in or for a business isn't permitted.

This is a summary; the licence text is what counts.

## Trademarks

PlayStation, DualSense and DualSense Edge are trademarks or registered trademarks of Sony Interactive Entertainment Inc. They're used here only to say which controller this software works with. This project is independent and is not affiliated with, sponsored by or endorsed by Sony. The tray icon is an original generic controller drawing.
