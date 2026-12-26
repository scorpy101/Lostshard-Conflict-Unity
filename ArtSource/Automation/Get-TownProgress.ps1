param([switch]$Watch, [switch]$HighQuality)

do {
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$references = @(Get-ChildItem (Join-Path $root 'ArtSource\References\TRELLIS') -Recurse -Filter '*.png' -File)
if ($HighQuality) {
    $masterRoot = Join-Path $root 'ArtSource\Generated\TownAssets_HQ'
    $stageRoot = Join-Path $root 'Unity\Assets\Lostshard\Generated\TownAssets_HQ'
    $generated = 0; $staged = 0; $prefabs = 0
    foreach ($reference in $references) {
        $relative = Join-Path $reference.Directory.Name $reference.BaseName
        $master = Join-Path $masterRoot $relative
        $stage = Join-Path $stageRoot $relative
        if (Test-Path -LiteralPath (Join-Path $master 'Master.glb')) { $generated++ }
        if ((Test-Path -LiteralPath (Join-Path $stage 'assetinfo.json')) -and (Test-Path -LiteralPath (Join-Path $stage 'Model.fbx'))) { $staged++ }
        if (Test-Path -LiteralPath (Join-Path $stage ($reference.BaseName + '.prefab'))) { $prefabs++ }
    }
    $running = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'python.exe' -and $_.CommandLine -match 'batch\.py' -and $_.CommandLine -match '--high-quality' })
    [PSCustomObject]@{ Total = $references.Count; GeneratedGLB = $generated; BlenderStaged = $staged; UnityPrefabs = $prefabs; BatchRunning = ($running.Count -gt 0) }
    $logPath = Join-Path $PSScriptRoot 'Logs\hq-batch-out.log'
    if (Test-Path -LiteralPath $logPath) {
        Get-Content -LiteralPath $logPath -Tail 100 | Where-Object { $_ -match '^(PROCESS|FAILED|SKIP|Staging finished)' } | Select-Object -Last 6
    }
    if ($Watch) { Start-Sleep -Seconds 15 }
    continue
}
$masters = @(Get-ChildItem (Join-Path $root 'ArtSource\Generated\TownAssets') -Recurse -Filter 'Master.glb' -File -ErrorAction SilentlyContinue)
$staged = @(Get-ChildItem (Join-Path $root 'Unity\Assets\Lostshard\Generated\TownAssets') -Recurse -Filter 'assetinfo.json' -File -ErrorAction SilentlyContinue)
$prefabs = @(Get-ChildItem (Join-Path $root 'Unity\Assets\Lostshard\Generated\TownAssets') -Recurse -Filter '*.prefab' -File -ErrorAction SilentlyContinue)
$running = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'python.exe' -and $_.CommandLine -match 'batch\.py' })
[PSCustomObject]@{
    ReferenceImages = $references.Count
    EligibleForBatch = $references.Count - @($references | Where-Object { $_.BaseName -eq 'Skull_Entrance' -and $_.Directory.Name -eq 'Chaos' }).Count
    GeneratedGLB = $masters.Count
    BlenderStaged = $staged.Count
    UnityPrefabs = $prefabs.Count
    BatchRunning = ($running.Count -gt 0)
}
$logPath = Join-Path $PSScriptRoot 'Logs\batch-out.log'
if (Test-Path $logPath) {
    Get-Content $logPath -Tail 100 | Where-Object { $_ -match '^(PROCESS|FAILED|SKIP|Staging finished)' } | Select-Object -Last 6
}
if ($Watch) { Start-Sleep -Seconds 15 }
} while ($Watch)
