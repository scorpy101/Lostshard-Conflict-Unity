$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$checkpoints = Join-Path $project 'Checkpoints'
$stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss.fff'
$destination = Join-Path $checkpoints "Playable-$stamp"
$artifacts = Join-Path $project '.launcher-build\checkpoint'
$staging = Join-Path $checkpoints ".Publishing-$stamp"
New-Item -ItemType Directory -Path $staging -Force | Out-Null

dotnet publish (Join-Path $project 'preview') -c Release --artifacts-path $artifacts -o $staging
if ($LASTEXITCODE) { throw 'Client publish failed.' }
dotnet publish (Join-Path $project 'server') -c Release --artifacts-path $artifacts -o (Join-Path $staging 'server')
if ($LASTEXITCODE) { throw 'Server publish failed.' }

New-Item -ItemType File -Path (Join-Path $staging 'desktop-fallback.ready') | Out-Null
Move-Item -LiteralPath $staging -Destination $destination
Write-Output (Join-Path $destination 'Lostshard.Preview.exe')
