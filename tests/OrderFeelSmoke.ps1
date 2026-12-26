$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/order-feel/checks'
& dotnet build (Join-Path $root 'protocol/Lostshard.Protocol.csproj') -c Release -o $build -v:q
if($LASTEXITCODE -ne 0){throw 'Protocol build failed.'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
function Assert($condition,$reason){if(-not $condition){throw $reason}}
Assert ([math]::Abs([Lostshard.Protocol.CombatAim]::HandReach - 2.6) -lt .001) 'Punch reach differs from intended 2.6m.'
Assert ([math]::Abs([Lostshard.Protocol.CombatAim]::SwordReach - 3.0) -lt .001) 'Sword reach differs from intended 3m.'
Assert ([Lostshard.Protocol.CombatAim]::ToolReach -gt [Lostshard.Protocol.CombatAim]::HandReach) 'Tools must reach farther than fists.'
Assert ([math]::Abs([Lostshard.Protocol.ForestRules]::HandReach - 3.15) -lt .001) 'Hand tree reach differs from client aim.'
$x=8.30
$z=48.06
Assert ([Lostshard.Protocol.OrderGeometry]::Solid($x,16.0,$z,.1)) 'Terrace tree missing server decoration collision.'
Assert (-not [Lostshard.Protocol.OrderGeometry]::Solid(2.5,8,44.3,.1)) 'Waterfall must remain non-solid.'
$spawn=[Lostshard.Protocol.WorldSites]::BlueSpawn
Assert (-not [Lostshard.Protocol.OrderGeometry]::Solid($spawn.X,$spawn.Y+.65,$spawn.Z,.15)) 'Added decoration blocks welcome-house spawn.'
'PASS: intended hand/tool/sword reach, synchronized terrace trunk, non-solid waterfall, clear spawn.'
