$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/order-checks'
& dotnet build (Join-Path $root 'protocol/Lostshard.Protocol.csproj') -c Release -o $build -v:q
if($LASTEXITCODE -ne 0){throw 'Protocol build failed.'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
function Assert($condition,$reason){if(-not $condition){throw $reason}}
$spawn=[Lostshard.Protocol.WorldSites]::BlueSpawn
Assert ([math]::Abs($spawn.Y-3.05) -lt .01) 'Spawn height does not match the authored upper floor.'
Assert (-not [Lostshard.Protocol.OrderGeometry]::Solid($spawn.X,$spawn.Y+.65,$spawn.Z,.15)) 'Spawn is inside a structure.'
Assert ([Lostshard.Protocol.OrderGeometry]::Solid(18.7258,2,21.153,.1)) 'Authored spawn wall is absent from server collision.'
Assert ([Lostshard.Protocol.OrderGeometry]::Solid(-30.3456,2,38.9675,.1)) 'Authored bank rear wall is absent from server collision.'
$support=[Lostshard.Protocol.OrderGeometry]::Support($spawn.X,$spawn.Z,$spawn.Y+.15)
Assert ([double]::IsFinite($support) -and [math]::Abs($support-$spawn.Y) -le .25) 'Spawn support exceeds collision-grid tolerance.'
Assert (-not [Lostshard.Protocol.TownLayout]::SolidStructure(60,1.5,60,.1)) 'Legacy outer-ward collision remains after visual replacement.'
Assert ([math]::Abs([Lostshard.Protocol.WorldTerrain]::Height(0,13)-.72) -lt .001) 'Town terrain and authored ground differ.'
$inside=@([Lostshard.Protocol.ForestRules]::Near(2.5,44.3,48)|Where-Object {[Lostshard.Protocol.OrderGeometry]::Contains($_.X,$_.Z,1)})
Assert ($inside.Count -eq 0) 'Harvestable trees overlap the authored town.'
$bank=[Lostshard.Protocol.TownBanks]::Order
Assert ($bank.AtCounter(-25.5,1.14,38.9675)) 'Authored bank counter is outside service reach.'
'PASS: authored collision resource, clear spawn, bank/spawn walls, support tolerance, legacy collision removal, terrain and forest exclusion, bank service reach.'
