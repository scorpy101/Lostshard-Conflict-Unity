param([int]$IntervalSeconds = 15)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$mutex = New-Object System.Threading.Mutex($false, 'Local\LostshardHQMilestoneWatcher')
if (-not $mutex.WaitOne(0)) { $mutex.Dispose(); exit }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$stage = Join-Path $root 'Unity\Assets\Lostshard\Generated\TownAssets_HQ'
$logs = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$statePath = Join-Path $logs 'hq-milestones.json'
$logPath = Join-Path $logs 'hq-milestones.log'
$sent = @()
if (Test-Path -LiteralPath $statePath) {
    $sent = @(Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json)
}
$icon = New-Object System.Windows.Forms.NotifyIcon
$icon.Icon = [System.Drawing.SystemIcons]::Information
$icon.Text = 'Lostshard HQ progress'
$icon.Visible = $true
function Show-Milestone([string]$message) {
    Add-Content -LiteralPath $logPath -Value "$(Get-Date -Format s) $message"
    $icon.BalloonTipTitle = 'Lostshard HQ assets'
    $icon.BalloonTipText = $message
    $icon.ShowBalloonTip(10000)
}
try {
    $idleChecks = 0
    while ($true) {
        $markers = @(Get-ChildItem -LiteralPath $stage -Recurse -Filter 'assetinfo.json' -File -ErrorAction SilentlyContinue | Where-Object { Test-Path -LiteralPath (Join-Path $_.DirectoryName 'Model.fbx') })
        $count = $markers.Count
        foreach ($threshold in @(40, 45, 50, 54)) {
            if ($count -ge $threshold -and $sent -notcontains $threshold) {
                Show-Milestone "$threshold of 54 assets are Blender-staged (currently $count)."
                $sent += $threshold
                ConvertTo-Json -InputObject @($sent) | Set-Content -LiteralPath $statePath
                # Allow Windows to display each notification separately.
                for ($i = 0; $i -lt 12; $i++) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Seconds 1 }
            }
        }
        if ($count -ge 54) { break }
        $batch = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'python.exe' -and $_.CommandLine -match 'batch\.py' -and $_.CommandLine -match '--high-quality' })
        if ($batch.Count -eq 0) { $idleChecks++ } else { $idleChecks = 0 }
        if ($idleChecks -ge 4) {
            Show-Milestone "HQ batch stopped at $count of 54. Check the batch log for failures."
            for ($i = 0; $i -lt 12; $i++) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Seconds 1 }
            break
        }
        for ($i = 0; $i -lt $IntervalSeconds; $i++) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Seconds 1 }
    }
} finally {
    $icon.Visible = $false
    $icon.Dispose()
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}
