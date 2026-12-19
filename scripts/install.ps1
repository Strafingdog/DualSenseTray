# Builds DualSenseTray in Release and installs it to %LOCALAPPDATA%\Programs\DualSenseTray (no admin needed).
#   pwsh -File scripts\install.ps1 [-NoTaskbarPin]
# -NoTaskbarPin leaves the tray icon wherever Windows puts it (Windows 11 hides new icons in the overflow area).
[CmdletBinding()]
param([switch]$NoTaskbarPin)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$target = Join-Path $env:LOCALAPPDATA 'Programs\DualSenseTray'
$exe = Join-Path $target 'DualSenseTray.exe'
$session = (Get-Process -Id $PID).SessionId

$identity = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if ($identity.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Warning "This prompt is running as administrator. DualSenseTray doesn't need it and will be started as your normal user."
}

# 1. Stop this user's installed copy so its files can be replaced (other sessions and same-named programs are left alone).
#    Ask it to exit cleanly first (that removes its tray icon); force it only if it doesn't go within 5 seconds.
$running = @(Get-Process DualSenseTray -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $session -and $_.Path -ieq $exe })
if ($running.Count -gt 0) {
    if (Test-Path $exe) { Start-Process -FilePath $exe -ArgumentList '--exit' -Wait }
    foreach ($p in $running) {
        if (-not $p.WaitForExit(5000)) {
            $p.Kill()
            $p.WaitForExit(5000) | Out-Null
        }
    }
}

# 2. Publish (framework-dependent: runs on the installed .NET 10 Desktop Runtime).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet publish (Join-Path $repo 'src\DualSenseTray') -c Release -r win-x64 --self-contained false -o $target --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }

# 3. Start it through Explorer, so it runs as the normal user even from an admin prompt.
#    On start it points the Start-with-Windows entry at itself (if that setting is on and the entry is free).
Start-Process -FilePath (Join-Path $env:WINDIR 'explorer.exe') -ArgumentList "`"$exe`""

# 4. Unless -NoTaskbarPin: once the shell has registered this exe's icon, set its own "show on taskbar" flag,
#    the same one Settings > Personalization > Taskbar > Other system tray icons sets.
$promoted = $false
if (-not $NoTaskbarPin) {
    $deadline = (Get-Date).AddSeconds(15)
    while (-not $promoted -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        Get-ChildItem 'HKCU:\Control Panel\NotifyIconSettings' -ErrorAction SilentlyContinue | ForEach-Object {
            $props = Get-ItemProperty $_.PSPath
            if ($props.ExecutablePath -and ($props.ExecutablePath -ieq $exe)) {
                Set-ItemProperty -Path $_.PSPath -Name IsPromoted -Value 1 -Type DWord
                $promoted = $true
            }
        }
    }
}

$run = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).DualSenseTray
"Installed to $target"
"Start with Windows entry: $run"
"Tray icon shown on taskbar: $promoted"
