$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build = Join-Path $root '_codex_build\server\'
& dotnet build (Join-Path $root 'server\Lostshard.Server.csproj') -c Release "-p:OutputPath=$build" -v:q
if ($LASTEXITCODE -ne 0) { throw 'Server build failed.' }
Add-Type -Path (Join-Path $root '_codex_build\server\Lostshard.Protocol.dll')
Add-Type -Path (Join-Path $root '_codex_build\server\Lostshard.Server.dll')
$assembly = [System.Reflection.Assembly]::LoadFrom((Join-Path $root '_codex_build\server\Lostshard.Server.dll'))
$kind = $assembly.GetType('ConstructionStore', $true)
$save = [string](Join-Path $root '_codex_build\inventory-smoke.json')
if (Test-Path $save) { Remove-Item -LiteralPath $save }
$world = [Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration])
$player = [Guid]::NewGuid()
$spawn = [Lostshard.Protocol.WorldSites]::BlueSpawn
function Open-Store {
    $ctor = $kind.GetConstructors([System.Reflection.BindingFlags]'Instance,Public,NonPublic')[0]
    $ctor.Invoke([object[]]@($save, $world))
}
function Use-Inventory($store, $action, [byte]$slot) {
    $kind.GetMethod('AccessInventory').Invoke($store, @($player, $spawn, $action, $slot))
}
$store = Open-Store
$grant = $kind.GetMethod('GrantItem').Invoke($store, @($player, 'planks', 70))
if ($grant -notlike 'Granted 70*') { throw $grant }
$initial = Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::Read) 0
if ($initial.Slots[0].Count -ne 64 -or $initial.Slots[1].Count -ne 6) { throw 'Initial stacks do not match.' }
Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::LeftClick) 0 | Out-Null
Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::RightClick) 27 | Out-Null
Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::LeftClick) 28 | Out-Null
Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::RightClick) 1 | Out-Null
Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::RightClick) 29 | Out-Null
Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::LeftClick) 30 | Out-Null
$moved = Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::Read) 0
$sum = ($moved.Slots | Measure-Object -Property Count -Sum).Sum
if ($sum -ne 70 -or $moved.Slots[27].Count -ne 1 -or $moved.Slots[28].Count -ne 63 -or
    $moved.Slots[29].Count -ne 1 -or $moved.Slots[30].Count -ne 2) { throw "Move/split failed: $sum" }
$store = Open-Store
$saved = Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::Read) 0
if ($saved.Slots[28].Count -ne 63 -or $saved.Slots[30].Count -ne 2) { throw 'Slots did not persist.' }
$dropped = Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::DropOne) 29
if ($dropped.Result -ne [Lostshard.Protocol.InventoryResult]::Dropped) { throw "Drop failed: $($dropped.Result)" }
$after = Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::Read) 0
if (($after.Slots | Measure-Object -Property Count -Sum).Sum -ne 69) { throw 'Dropped item was not removed.' }
$recovery = $kind.GetMethod('Bank').Invoke($store, @($player, $spawn, [Lostshard.Protocol.CombatIntent]::RecoverGold))
if ($recovery -ne [Lostshard.Protocol.CombatNotice]::PurseRecovered) { throw "Recovery failed: $recovery" }
$recovered = Use-Inventory $store ([Lostshard.Protocol.InventoryAction]::Read) 0
if (($recovered.Slots | Measure-Object -Property Count -Sum).Sum -ne 70) { throw 'Recovered item was not restored.' }
'Inventory move, split, persistence, drop and recovery: PASS'
$fullPlayer = [Guid]::NewGuid()
$materials = @('timber','planks','stone','stoneblocks','sticks','berries','rawmeat','cookedmeat',
    'stew','copper','iron','coal','glassblocks','doors','chests','campfire','arrows','rawfish')
foreach ($item in $materials) {
    $granted = $kind.GetMethod('GrantItem').Invoke($store, @($fullPlayer, $item, 100))
    if ($granted -notlike 'Granted 100*') { throw "Could not fill inventory with ${item}: $granted" }
    Start-Sleep -Milliseconds 40
}
$extra = $kind.GetMethod('GrantItem').Invoke($store, @($fullPlayer, 'cookedfish', 100))
if ($extra -notlike '*could not be saved*') { throw "Full inventory accepted new items: $extra" }
'Inventory capacity: PASS'
