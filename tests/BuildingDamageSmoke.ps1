param([string]$BuildPath='_codex_build/building-damage15/server')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));$build=Join-Path $root $BuildPath
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll');$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'));$type=$assembly.GetType('ConstructionStore',$true)
$folder=Join-Path $root '_codex_build/building-damage15/tests';New-Item -ItemType Directory -Force $folder|Out-Null
$save=Join-Path $folder ('damage-'+[Guid]::NewGuid().ToString('N')+'.json');$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration]);$id=[Guid]::NewGuid();$script:tick=10000
function Assert($ok,$why){if(-not $ok){throw $why}}
function Open-Store{$store=$type.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0].Invoke([object[]]@([string]$save,[Lostshard.Protocol.WorldGeneration]$world));$type.GetField('moduleStrikeClock',[Reflection.BindingFlags]'NonPublic,Instance').SetValue($store,[Func[long]]{return $script:tick});return $store}
function Block($x=0,$y=0,$z=0,$m=0){[Lostshard.Protocol.WorldBlock]::new($x,$y,$z,$m)}
function Pose($x,$y,$z,$yaw=0,$pitch=0,$gear=[Lostshard.Protocol.EquipmentLook]::StoneAxe){[Lostshard.Protocol.PlayerPose]::new($id,[single]$x,[single]$y,[single]$z,[single]$yaw,[byte]0,0,[single]$pitch,[byte]0,0,[Lostshard.Protocol.EquipmentLook]$gear,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
function Request($action,$block,$creative=$false,$who=$id){$type.GetMethod('Resolve').Invoke($script:store,[object[]]@([Lostshard.Protocol.BuildAction]$action,[Lostshard.Protocol.WorldBlock]$block,[long]0,[Guid]$who,[Lostshard.Protocol.PlayerPose]$script:actor,[Guid]::Empty,[Lostshard.Protocol.PlayerPose[]]@(),[bool]$creative))}
function Modules{$r=Request 40 (Block);[Lostshard.Protocol.ModularBuilding]::Decode($r.Blocks)}
function Grant($item,$quantity=64){$r=$type.GetMethod('GrantItem').Invoke($script:store,@($id,$item,[int]$quantity));Assert ($r -like 'Granted*' -or $r -like '*already*') $r}
function Inventory{$type.GetMethod('AccessInventory').Invoke($script:store,@($id,[Lostshard.Protocol.TravelPoint]::new($actor.X,$actor.Y,$actor.Z),[Lostshard.Protocol.InventoryAction]::Read,[byte]0))}
function Total($item){[int]((Inventory).Slots|Where-Object Item -eq $item|Measure-Object Count -Sum).Sum}
function Loot{$type.GetMethod('ReadVisibleLoot').Invoke($script:store,@([Lostshard.Protocol.TravelPoint]::new($actor.X,$actor.Y,$actor.Z)))}
function Recover{$type.GetMethod('Bank').Invoke($script:store,@($id,[Lostshard.Protocol.TravelPoint]::new($actor.X,$actor.Y,$actor.Z),[Lostshard.Protocol.CombatIntent]::RecoverGold))}
function Encode($m){Block ([Math]::Round($m.X*1000)) ([Math]::Round($m.Y*1000)) ([Math]::Round($m.Z*1000)) ([int]$m.Kind+([int]$m.Tier -shl 5)+([int][Math]::Round($m.Yaw/30) -shl 7))}
function Place($m,$creative=$false){$script:actor=Pose ($m.X-3.7) ($m.Y-.75) ($m.Z-2.8);$r=Request 41 (Encode $m) $creative;Assert ($r.Notice -eq 'Changed') "Place $($m.Kind): $($r.Notice)";@(Modules|Sort-Object Id -Descending)[0]}
function AimWall($m,$gear=[Lostshard.Protocol.EquipmentLook]::StoneAxe){$script:actor=Pose $m.X ($m.Y+.02) ($m.Z-1.6) 0 0 $gear}
function Strike($m,$creative=$false){$script:tick+=500;Request 46 (Block $m.Id) $creative}
$store=Open-Store
Grant buildingplan 1;Grant planks;Grant stoneaxe 1;Grant copperpick 1
$base=$null
foreach($x in @(90,-90,99,-99,108)){
 foreach($z in @(-90,-99,90,-72)){
  $m=[Lostshard.Protocol.BuildingModule]::new();$m.Kind='Foundation';$m.X=$x;$m.Z=$z;$m.Y=[Lostshard.Protocol.WorldTerrain]::Height($x,$z)+.75
  $script:actor=Pose ($x-3.7) ($m.Y-.75) ($z-2.8);$r=Request 41 (Encode $m)
  if($r.Notice -eq 'Changed'){$base=@(Modules)[0];break}
 };if($base){break}
}
Assert ($null -ne $base) 'No legal site'
$candidate=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::Wall,[Lostshard.Protocol.BuildingTier]::Wood))[0]
$wall=Place $candidate;AimWall $wall
$r=Strike $wall;Assert ($r.Notice -eq 'Changed' -and @(Modules|Where-Object Id -eq $wall.Id)[0].Health -eq 400) 'Axe damage incorrect'
$rapid=Request 46 (Block $wall.Id);Assert ($rapid.Notice -eq 'HitCooldown') 'Rapid hits bypassed cooldown'
AimWall $wall ([Lostshard.Protocol.EquipmentLook]::CopperPick);$r=Strike $wall;Assert ($r.Notice -eq 'NeedAxe') 'Pick damaged wood'
AimWall $wall ([Lostshard.Protocol.EquipmentLook]::WoodenAxe);$r=Strike $wall;Assert ($r.Notice -eq 'NeedMaterial') 'Unowned axe accepted'
AimWall $wall;$r=Request 46 (Block $wall.Id) $false ([Guid]::NewGuid());Assert ($r.Notice -eq 'Protected') 'Foreign building damaged'
$actor=Pose $wall.X $wall.Y ($wall.Z-6);$r=Strike $wall;Assert ($r.Notice -eq 'OutOfReach') 'Remote hit accepted'
AimWall $wall;$actor=Pose $wall.X $wall.Y ($wall.Z-1.6) 3.14;$r=Strike $wall;Assert ($r.Notice -eq 'OutOfReach') 'Hit while looking away'
$store=Open-Store;Assert (@(Modules|Where-Object Id -eq $wall.Id)[0].Health -eq 400) 'Damaged health not persisted';AimWall $wall
# Existing legacy cell occlusion must also block modular strikes.
$block=Block ([Math]::Floor($wall.X/.75)) ([Math]::Floor(($actor.Y+1.38)/.75)) ([Math]::Floor($wall.Z/.75)-2) 0
$actor=Pose $wall.X $wall.Y ($wall.Z-2.5);$obstacle=Request 1 $block $true;Assert ($obstacle.Notice -eq 'Changed') 'Occlusion fixture failed'
$r=Strike $wall;Assert ($r.Notice -eq 'OutOfReach') 'Hit through legacy block';$null=Request 2 $block $true
AimWall $wall
while(@(Modules|Where-Object Id -eq $wall.Id).Count -gt 0){$r=Strike $wall;Assert ($r.Notice -eq 'Changed') "Wood break: $($r.Notice)"}
$before=Total Planks;Assert ((Loot).Count -eq 1) 'No refund bag';Assert ((Recover) -eq 'PurseRecovered' -and (Total Planks)-$before -eq 10) 'Wood refund incorrect'
# Upgrade costs are retained across tiers; a failed final save must not create loot.
Grant planks 100;Grant stoneblocks 100;Grant iron 100
$wall=Place $candidate;AimWall $wall
Assert ((Request 43 (Block $wall.Id)).Notice -eq 'Changed') 'Stone upgrade failed';Assert ((Request 43 (Block $wall.Id)).Notice -eq 'Changed') 'Metal upgrade failed'
$r=Strike $wall;Assert ($r.Notice -eq 'NeedPick') 'Axe damaged metal'
AimWall $wall ([Lostshard.Protocol.EquipmentLook]::CopperPick);$r=Strike $wall;Assert ($r.Notice -eq 'Changed' -and @(Modules|Where-Object Id -eq $wall.Id)[0].Health -eq 1850) 'Pick damage incorrect'
$original=[IO.File]::GetAttributes($save);$script:tick+=500
try{[IO.File]::SetAttributes($save,$original -bor [IO.FileAttributes]::ReadOnly);$failed=Request 46 (Block $wall.Id) $true;Assert ($failed.Notice -eq 'SaveFailed' -and @(Modules|Where-Object Id -eq $wall.Id)[0].Health -eq 1850 -and (Loot).Count -eq 0) 'Destruction rollback failed'}finally{[IO.File]::SetAttributes($save,$original)}
$beforeW=Total Planks;$beforeS=Total StoneBlocks;$beforeM=Total Iron;$r=Strike $wall $true;Assert ($r.Notice -eq 'Changed') 'Final metal break failed';$null=Recover
Assert ((Total Planks)-$beforeW -eq 10 -and (Total StoneBlocks)-$beforeS -eq 10 -and (Total Iron)-$beforeM -eq 20) 'Paid upgrade costs not returned'
# Parent destruction removes/refunds its support descendants once.
Grant planks -100;Grant planks 64
$wall=Place $candidate;$floor=Place @([Lostshard.Protocol.ModularBuilding]::Attachments($wall,[Lostshard.Protocol.BuildingKind]::Floor,[Lostshard.Protocol.BuildingTier]::Wood))[0]
$fromX=$base.X-2.5;$fromY=$base.Y+.02;$targetX=$base.X-1;$pitch=[Math]::Atan2($base.Y-($fromY+1.38),1.5);$actor=Pose $fromX $fromY $base.Z ([Math]::PI/2) $pitch
$before=Total Planks;$r=Strike $base $true;Assert ($r.Notice -eq 'Changed' -and @(Modules).Count -eq 0) 'Support descendants remained floating';$null=Recover
Assert ((Total Planks)-$before -eq 30) 'Cascade refund incorrect';$again=Strike $base $true;Assert ($again.Notice -eq 'Invalid' -and (Loot).Count -eq 0) 'Duplicate destruction minted loot'
# Free admin construction consumes nothing and cannot mint salvage.
$before=Total Planks;$free=Place $base $true;Assert ((Total Planks) -eq $before) 'Creative placement spent resources'
$actor=Pose ($free.X-2.5) ($free.Y+.02) $free.Z ([Math]::PI/2) $pitch;$r=Strike $free $true;Assert ($r.Notice -eq 'Changed' -and (Loot).Count -eq 0) 'Free building minted materials'
$result=[ordered]@{result='PASS';checks='tools/ownership/aim/range/occlusion/cooldown, saved health, full paid upgrade refunds, support cascade, permanent failure rollback, exact-once loot and free-build conservation';save=$save};$result|ConvertTo-Json|Set-Content (Join-Path $folder 'damage-results.json');$result|ConvertTo-Json
