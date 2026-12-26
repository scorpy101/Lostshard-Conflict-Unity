$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/inventory-checks'
& dotnet build (Join-Path $root 'server/Lostshard.Server.csproj') -c Release -o $build -v:q
if ($LASTEXITCODE -ne 0) { throw 'Server build failed.' }
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'))
$kind=$assembly.GetType('ConstructionStore',$true)
$save=[string](Join-Path $build 'interactions.json')
if(Test-Path -LiteralPath $save){Remove-Item -LiteralPath $save}
$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration])
$player=[Guid]::NewGuid();$spawn=[Lostshard.Protocol.WorldSites]::BlueSpawn
function Open-Store {
    $kind.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0].Invoke([object[]]@($save,$world))
}
function Use-Inventory($action,[byte]$slot){$kind.GetMethod('AccessInventory').Invoke($script:store,@($player,$spawn,[Enum]::ToObject([Lostshard.Protocol.InventoryAction],[byte]$action),$slot))}
function Assert($condition,$reason){if(-not $condition){throw $reason}}
$store=Open-Store
foreach($entry in @(@('planks',70),@('timber',5),@('berries',3))){
    $grant=$kind.GetMethod('GrantItem').Invoke($store,@($player,[string]$entry[0],[int]$entry[1]))
    Assert ($grant -like 'Granted*') $grant
}
$start=Use-Inventory 0 0
$total=($start.Slots|Measure-Object Count -Sum).Sum
$moved=Use-Inventory 5 0
Assert ($moved.Slots[27].Count -eq 64 -and $moved.Slots[0].Count -eq 0) 'Quick move to hotbar failed.'
$moved=Use-Inventory 5 1
Assert ($moved.Slots[28].Count -eq 6) 'Quick move did not skip full stack.'
$moved=Use-Inventory 5 28
Assert ($moved.Slots[0].Count -eq 6 -and $moved.Slots[28].Count -eq 0) 'Quick move back to backpack failed.'
$swapped=Use-Inventory 7 2
Assert ($swapped.Slots[28].Item -eq [Lostshard.Protocol.InventoryItem]::Timber -and $swapped.Slots[28].Count -eq 5) 'Number-key hotbar swap failed.'
Use-Inventory 1 0 | Out-Null
$placed=Use-Inventory 34 1
Assert ($placed.Slots[1].Count -eq 3 -and $placed.Slots[36].Count -eq 3) 'Counted cursor placement failed.'
$clamped=Use-Inventory 95 2
Assert ($clamped.Slots[2].Count -eq 3 -and $clamped.Slots[36].Count -eq 0) 'Placement did not clamp to saved cursor quantity.'
Use-Inventory 1 2 | Out-Null
$before=Use-Inventory 0 0
$full=Use-Inventory 1 27
Assert ($full.Result -eq [Lostshard.Protocol.InventoryResult]::Full -and $full.Slots[27].Count -eq 64 -and $full.Slots[36].Count -eq 3) 'Clicking a full matching stack changed items.'
Use-Inventory 1 2 | Out-Null
$invalid=Use-Inventory 5 36
Assert ($invalid.Result -eq [Lostshard.Protocol.InventoryResult]::Denied) 'Quick move accepted the cursor as a source.'
$random=[Random]::new(317)
for($i=0;$i -lt 40;$i++){
    $action=@(1,2,5,6,7,8,9,34,95)[$random.Next(9)]
    $reply=Use-Inventory $action ([byte]$random.Next(36))
    Assert (($reply.Slots|Measure-Object Count -Sum).Sum -eq $total) "Item conservation failed after action $action."
    Assert (@($reply.Slots|Where-Object {$_.Count -gt 64}).Count -eq 0) 'Stack limit exceeded.'
}
$last=Use-Inventory 0 0
$snapshot=($last.Slots|ForEach-Object {"$($_.Item):$($_.Count)"}) -join ','
$store=Open-Store
$reloaded=Use-Inventory 0 0
Assert ((($reloaded.Slots|ForEach-Object {"$($_.Item):$($_.Count)"}) -join ',') -eq $snapshot) 'Advanced inventory actions did not persist.'
'PASS: quick transfer, hotbar swap, counted placement, full-stack handling, invalid action, mixed-action conservation and saved reload.'
