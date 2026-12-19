# Removes DualSenseTray: stops it, removes its Start-with-Windows entry, deletes the installed app and its log, and
# (unless -KeepSettings) its settings, learned battery timings and warning state. Preview with -WhatIf.
#   pwsh -File scripts\uninstall.ps1 [-KeepSettings] [-WhatIf]
[CmdletBinding(SupportsShouldProcess)]
param([switch]$KeepSettings)
$ErrorActionPreference = 'Stop'
$appDir = Join-Path $env:LOCALAPPDATA 'Programs\DualSenseTray'
$logDir = Join-Path $env:LOCALAPPDATA 'DualSenseTray'
$dataDir = Join-Path $env:APPDATA 'DualSenseTray'
$exe = Join-Path $appDir 'DualSenseTray.exe'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$session = (Get-Process -Id $PID).SessionId

# 1. Ask this user's installed copy to exit cleanly (removes its tray icon); force it only if it doesn't go.
#    Other sessions and same-named programs are left alone.
$running = @(Get-Process DualSenseTray -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $session -and $_.Path -ieq $exe })
if ($running.Count -gt 0 -and $PSCmdlet.ShouldProcess('DualSenseTray', 'Stop the running app')) {
    if (Test-Path $exe) { Start-Process -FilePath $exe -ArgumentList '--exit' -Wait }
    foreach ($p in $running) { if (-not $p.WaitForExit(5000)) { $p.Kill(); $p.WaitForExit(5000) | Out-Null } }
}

# 2. Start-with-Windows entry, only if it's this install's.
$entry = (Get-ItemProperty $runKey -ErrorAction SilentlyContinue).DualSenseTray
if ($entry -and ($entry.Trim('"') -ieq $exe) -and $PSCmdlet.ShouldProcess("$runKey\DualSenseTray", 'Remove startup entry')) {
    Remove-ItemProperty -Path $runKey -Name DualSenseTray
}

# 3. The app and its log, and (unless kept) its settings.
if ((Test-Path $appDir) -and $PSCmdlet.ShouldProcess($appDir, 'Delete installed app')) { Remove-Item $appDir -Recurse -Force }
if ((Test-Path $logDir) -and $PSCmdlet.ShouldProcess($logDir, 'Delete log')) { Remove-Item $logDir -Recurse -Force }
if (-not $KeepSettings -and (Test-Path $dataDir) -and $PSCmdlet.ShouldProcess($dataDir, 'Delete settings, learned timings and warning state')) {
    Remove-Item $dataDir -Recurse -Force
}

if (-not $WhatIfPreference) {
    "DualSenseTray removed." + $(if ($KeepSettings) { " Settings kept in $dataDir." } else { '' })
}
