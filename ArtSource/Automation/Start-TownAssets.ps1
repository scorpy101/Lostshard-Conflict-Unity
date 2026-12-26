param(
    [string]$Asset,
    [switch]$All,
    [switch]$HighQuality
)

$ErrorActionPreference = 'Stop'
if (($Asset -and $All) -or (-not $Asset -and -not $All)) {
    throw 'Choose -Asset "Order/Wall_Straight" or -All.'
}
$trellis = 'C:\AI\trellis2-stableprojectorz_v24'
$python = Join-Path $trellis 'code\venv\Scripts\python.exe'
$launcher = Join-Path $trellis 'run-stableprojectorz\run-stableprojectorz.bat'
$statusUrl = 'http://127.0.0.1:7960/status'
try {
    $null = Invoke-RestMethod $statusUrl -TimeoutSec 3
} catch {
    Start-Process -FilePath 'cmd.exe' -ArgumentList '/c', $launcher -WindowStyle Hidden | Out-Null
    $ready = $false
    for ($attempt = 0; $attempt -lt 120; $attempt++) {
        try {
            $null = Invoke-RestMethod $statusUrl -TimeoutSec 3
            $ready = $true
            break
        } catch { Start-Sleep -Seconds 5 }
    }
    if (-not $ready) { throw 'TRELLIS API did not start. Open the StableProjectorz API launcher to inspect its output.' }
}
$arguments = @((Join-Path $PSScriptRoot 'batch.py'))
if ($All) { $arguments += '--all' } else { $arguments += @('--asset', $Asset) }
if ($HighQuality) {
    $arguments += '--high-quality'
    $logFolder = Join-Path $PSScriptRoot 'Logs'
    New-Item -ItemType Directory -Path $logFolder -Force | Out-Null
    & $python @arguments | Tee-Object -FilePath (Join-Path $logFolder 'hq-batch-out.log')
} else {
    & $python @arguments
}
exit $LASTEXITCODE
