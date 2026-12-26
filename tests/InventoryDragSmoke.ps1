$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/skeleton-phase/checks'
& dotnet build (Join-Path $root 'server/Lostshard.Server.csproj') -c Release -o $build -v:q
if($LASTEXITCODE-ne 0){throw 'Build failed'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'));$kind=$assembly.GetType('ConstructionStore',$true)
[string]$save=Join-Path $build ('drag-'+[Guid]::NewGuid().ToString('N')+'.json');$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration]);$player=[Guid]::NewGuid();$spawn=[Lostshard.Protocol.WorldSites]::BlueSpawn
function OpenStore{$kind.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($save,$world))}
$store=OpenStore
function UseInventory([byte]$action,[byte]$slot){$kind.GetMethod('AccessInventory').Invoke($script:store,@($player,$spawn,[Enum]::ToObject([Lostshard.Protocol.InventoryAction],$action),$slot))}
function Assert($condition,$message){if(-not $condition){throw $message}}
foreach($entry in @(@('planks',70),@('timber',5),@('berries',3))){$reply=$kind.GetMethod('GrantItem').Invoke($store,@($player,[string]$entry[0],[int]$entry[1]));Assert ($reply-like 'Granted*') $reply}
$initial=UseInventory 0 0;$total=($initial.Slots|Measure-Object Count -Sum).Sum
$m=UseInventory (96+27) 0;Assert ($m.Slots[27].Count-eq 64 -and $m.Slots[0].Count-eq 0 -and $m.Slots[36].Count-eq 0) 'Backpack-to-hotbar drag failed'
$m=UseInventory (96+28) 27;Assert ($m.Slots[28].Count-eq 64 -and $m.Slots[27].Count-eq 0) 'Hotbar-to-hotbar drag failed'
$m=UseInventory (96+1) 28;Assert ($m.Slots[1].Count-eq 64 -and $m.Slots[28].Count-eq 6) 'Merge capacity failed'
$m=UseInventory (96+2) 1;Assert ($m.Slots[2].Item-eq [Lostshard.Protocol.InventoryItem]::Planks -and $m.Slots[1].Item-eq [Lostshard.Protocol.InventoryItem]::Timber) 'Atomic occupied swap failed'
$m=UseInventory (132+5) 2;Assert ($m.Slots[2].Count-eq 32 -and $m.Slots[5].Count-eq 32) 'Half-stack drag failed'
$before=$m.Slots|ConvertTo-Json -Compress
$m=UseInventory (132+3) 2;Assert ($m.Result-eq [Lostshard.Protocol.InventoryResult]::Denied) 'Split onto different item should be denied'
Assert (($m.Slots|ConvertTo-Json -Compress)-eq $before) 'Rejected split changed inventory'
$m=UseInventory (96+2) 2;Assert ($m.Result-eq [Lostshard.Protocol.InventoryResult]::Denied) 'Self move accepted'
$m=UseInventory 168 2;Assert ($m.Result-eq [Lostshard.Protocol.InventoryResult]::Denied) 'Invalid destination accepted'
UseInventory 1 1|Out-Null;$m=UseInventory (96+30) 36;Assert ($m.Slots[36].Count-eq 0 -and $m.Slots[30].Count-eq 5) 'Legacy carried stack recovery failed'
for($i=0;$i-lt 60;$i++){$m=UseInventory ([byte](96+(($i*7)%36))) ([byte](($i*13)%36));Assert (($m.Slots|Measure-Object Count -Sum).Sum-eq $total) 'Mixed drags changed totals'}
$before=$m.Slots|ConvertTo-Json -Compress;$store=OpenStore;$loaded=UseInventory 0 0;Assert (($loaded.Slots|ConvertTo-Json -Compress)-eq $before) 'Drag positions did not persist'
'PASS: direct backpack/hotbar moves, merges, atomic swaps, half stacks, rejected targets, legacy cursor recovery, conservation and saved positions.'
