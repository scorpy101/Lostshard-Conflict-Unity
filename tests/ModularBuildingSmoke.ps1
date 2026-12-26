param([string]$BuildPath='_codex_build/modular-building14/server',[switch]$Matrix)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root $BuildPath
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'))
$type=$assembly.GetType('ConstructionStore',$true)
$folder=Join-Path $root '_codex_build/modular-building14/tests'
New-Item -ItemType Directory -Force $folder|Out-Null
$save=Join-Path $folder ('modules-'+[Guid]::NewGuid().ToString('N')+'.json')
$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration]);$id=[Guid]::NewGuid()
function Open-Store{$type.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0].Invoke([object[]]@([string]$save,[Lostshard.Protocol.WorldGeneration]$world))}
function Assert($value,$why){if(-not $value){throw $why}}
function Pose($who,$x,$y,$z){[Lostshard.Protocol.PlayerPose]::new($who,[single]$x,[single]$y,[single]$z,0,[byte]0,0,0,[byte]0,0,[Lostshard.Protocol.EquipmentLook]::Empty,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
function Block($x,$y,$z,$m){[Lostshard.Protocol.WorldBlock]::new($x,$y,$z,$m)}
function Request($action,$block,$who=$id,$pose=$script:actor,$creative=$false,$occupants=@()){$type.GetMethod('Resolve').Invoke($script:store,[object[]]@([Lostshard.Protocol.BuildAction]$action,[Lostshard.Protocol.WorldBlock]$block,[long]0,[Guid]$who,[Lostshard.Protocol.PlayerPose]$pose,[Guid]::Empty,[Lostshard.Protocol.PlayerPose[]]$occupants,[bool]$creative))}
function Modules($reply){[Lostshard.Protocol.ModularBuilding]::Decode($reply.Blocks)}
function Encode($m){Block ([Math]::Round($m.X*1000)) ([Math]::Round($m.Y*1000)) ([Math]::Round($m.Z*1000)) ([int]$m.Kind+([int]$m.Tier -shl 5)+([int][Math]::Round($m.Yaw/30) -shl 7))}
function Grant($name,$count=64){$r=$type.GetMethod('GrantItem').Invoke($script:store,@($id,$name,[int]$count));Assert ($r -like 'Granted*' -or $r -like '*already*') $r}
function Pack($who=$id){$pos=[Lostshard.Protocol.TravelPoint]::new($actor.X,$actor.Y,$actor.Z);$type.GetMethod('AccessInventory').Invoke($script:store,@($who,$pos,[Lostshard.Protocol.InventoryAction]::Read,[byte]0))}
function Total($item,$who=$id){[int]( (Pack $who).Slots|Where-Object Item -eq $item|Measure-Object Count -Sum).Sum}
function Place($m){$script:actor=Pose $id ($m.X-3.7) ([Math]::Max($m.Y-0.75,0)) ($m.Z-2.8);Request 41 (Encode $m)}
$store=Open-Store
Grant planks 64;Grant sticks 4
$actor=Pose $id 90 1 -90
$craft=Request 45 (Block 0 0 0 0)
Assert ($craft.Notice -eq 'Changed') "Craft plan: $($craft.Notice)"
Assert ((Total BuildingPlan) -eq 1 -and (Total Planks) -eq 62 -and (Total Sticks) -eq 3) 'Plan recipe debit/count incorrect'
$again=Request 45 (Block 0 0 0 0);Assert ($again.Notice -ne 'Changed' -and (Total Planks) -eq 62) 'Plan crafted twice'
$base=$null
foreach($x in @(90,-90,99,-99,108,-108)){
 foreach($z in @(-90,-99,90,99,-72)){
  $ground=[Lostshard.Protocol.WorldTerrain]::Height($x,$z)
  if($ground -lt 0){continue}
  $m=[Lostshard.Protocol.BuildingModule]::new();$m.Kind=[Lostshard.Protocol.BuildingKind]::Foundation;$m.X=$x;$m.Z=$z;$m.Y=$ground+.75
  $response=Place $m
  if($response.Notice -eq 'Changed'){$base=@(Modules $response)[0];break}
 }
 if($null -ne $base){break}
}
Assert ($null -ne $base) 'No legal foundation site found'
$before=Total Planks;$dupe=Place $base;Assert ($dupe.Notice -ne 'Changed' -and (Total Planks) -eq $before) 'Duplicate spent resources'
Grant planks;Grant stoneblocks;Grant iron
$poor=[Guid]::NewGuid();$m=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::Wall,[Lostshard.Protocol.BuildingTier]::Wood))[0]
$poorPose=Pose $poor ($m.X-3.7) $base.Y ($m.Z-2.8)
$denied=Request 41 (Encode $m) $poor $poorPose;Assert ($denied.Notice -ne 'Changed') 'Missing plan/resources allowed'
$wall=Place $m;Assert ($wall.Notice -eq 'Changed') "Wall failed: $($wall.Notice)"
$wallModule=@(Modules $wall|Where-Object Kind -eq Wall)[0]
$upgrade=Request 43 (Block $wallModule.Id 0 0 0);Assert ($upgrade.Notice -eq 'Changed') "Wood to stone: $($upgrade.Notice)"
$stone=@(Modules $upgrade|Where-Object Id -eq $wallModule.Id)[0];Assert ($stone.Tier -eq 'Stone' -and $stone.X -eq $wallModule.X) 'Upgrade moved piece'
$upgrade=Request 43 (Block $wallModule.Id 0 0 0);Assert ($upgrade.Notice -eq 'Changed') "Stone to metal: $($upgrade.Notice)"
$metal=@(Modules $upgrade|Where-Object Id -eq $wallModule.Id)[0];Assert ($metal.Tier -eq 'Metal' -and $metal.Health -eq [Lostshard.Protocol.ModularBuilding]::MaxHealth($metal.Kind,$metal.Tier)) 'Tier/health not authoritative'
# Independent legal fixtures on the other edges of the foundation.
Grant planks
$frame=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::DoubleDoorway,[Lostshard.Protocol.BuildingTier]::Wood))[2]
$frameReply=Place $frame;Assert ($frameReply.Notice -eq 'Changed') "Double frame: $($frameReply.Notice)"
$frame=@(Modules $frameReply|Where-Object Kind -eq DoubleDoorway)[0]
$door=@([Lostshard.Protocol.ModularBuilding]::Attachments($frame,[Lostshard.Protocol.BuildingKind]::DoubleDoor,[Lostshard.Protocol.BuildingTier]::Wood))[0]
$doorReply=Place $door;Assert ($doorReply.Notice -eq 'Changed') "Double door: $($doorReply.Notice)"
$door=@(Modules $doorReply|Where-Object Kind -eq DoubleDoor)[0]
$actor=Pose $id ($door.X-3) $door.Y ($door.Z-1)
$open=Request 42 (Block $door.Id 0 0 0);Assert ($open.Notice -eq 'Changed') "Door open: $($open.Notice)"
Assert (@(Modules $open|Where-Object Id -eq $door.Id)[0].Open) 'Door state not saved'
$occupant=Pose ([Guid]::NewGuid()) $door.X $door.Y $door.Z
$blocked=Request 42 (Block $door.Id 0 0 0) $id $actor $false @($occupant);Assert ($blocked.Notice -eq 'DoorwayOccupied') 'Door closed on occupant'
$closed=Request 42 (Block $door.Id 0 0 0);Assert ($closed.Notice -eq 'Changed') 'Door close failed'
Grant planks
$window=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::WindowWall,[Lostshard.Protocol.BuildingTier]::Wood))[1]
$windowReply=Place $window;Assert ($windowReply.Notice -eq 'Changed') "Corner window: $($windowReply.Notice)"
$window=@(Modules $windowReply|Where-Object Kind -eq WindowWall)[0]
$bars=@([Lostshard.Protocol.ModularBuilding]::Attachments($window,[Lostshard.Protocol.BuildingKind]::WindowBars,[Lostshard.Protocol.BuildingTier]::Metal))[0]
$barsReply=Place $bars;Assert ($barsReply.Notice -eq 'Changed') "Separate metal bars: $($barsReply.Notice)"
$triangle=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::TriangleFoundation,[Lostshard.Protocol.BuildingTier]::Wood))[3]
$triReply=Place $triangle;Assert ($triReply.Notice -eq 'Changed') "Triangle join: $($triReply.Notice)"
$triangle=@(Modules $triReply|Where-Object Kind -eq TriangleFoundation)[0]
$triPoints=[Lostshard.Protocol.ModularBuilding]::Hulls($triangle)[0].Transform($triangle).Vertices
$edge=[Lostshard.Protocol.ModularBuilding]::Sockets($base)[3].Position
Assert ([Math]::Abs(($triPoints[0].X+$triPoints[1].X)/2-$edge.X) -lt .003) 'Triangle shared edge misaligned'
# Parent protection and floating rejection.
$float=$triangle.Copy();$float.Kind=[Lostshard.Protocol.BuildingKind]::Wall;$float.X+=10;$float.Y+=4
$floatReply=Place $float;Assert ($floatReply.Notice -ne 'Changed') 'Floating wall accepted'
$actor=Pose $id ($base.X-3.7) $base.Y ($base.Z-2.8)
$delete=Request 44 (Block $base.Id 0 0 0);Assert ($delete.Notice -ne 'Changed') 'Supporting foundation removed'
$actor=Pose $id ($door.X-3) $door.Y ($door.Z-1)
$savedOpen=Request 42 (Block $door.Id 0 0 0);Assert ($savedOpen.Notice -eq 'Changed') 'Save-open door toggle failed'
$count=(Modules (Request 40 (Block 0 0 0 0))).Count
$store=Open-Store;$loaded=Modules (Request 40 (Block 0 0 0 0));Assert ($loaded.Count -eq $count) 'Module persistence lost'
Assert (@($loaded|Where-Object Id -eq $door.Id)[0].Open) 'Open door did not survive reload'
$loadedMetal=@($loaded|Where-Object Id -eq $wallModule.Id)[0]
Assert ($loadedMetal.Tier -eq 'Metal' -and $loadedMetal.Owner -eq $id -and $loadedMetal.Health -eq $metal.Health -and $loadedMetal.Parent -eq $base.Id) 'Module tier/owner/health/parent did not survive reload'
Assert ((Total BuildingPlan) -eq 1) 'Plan item disappeared on reload'
Assert ([IO.File]::ReadAllText((Join-Path $root 'protocol/ModularBuilding.cs')) -eq [IO.File]::ReadAllText((Join-Path $root 'Unity/Assets/Lostshard/Scripts/World/ModularBuilding.cs'))) 'Shared rules differ'
# A permanent rename failure must leave inventory and modules unchanged after bounded retry.
$rollback=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::Foundation,[Lostshard.Protocol.BuildingTier]::Wood))[1]
Grant planks;$beforeCost=Total Planks
$originalAttributes=[IO.File]::GetAttributes($save)
try{
 [IO.File]::SetAttributes($save,($originalAttributes -bor [IO.FileAttributes]::ReadOnly))
 $failed=Place $rollback
 Assert ($failed.Notice -eq 'SaveFailed') "Permanent failure returned $($failed.Notice)"
 Assert ((Total Planks) -eq $beforeCost -and (Modules $failed).Count -eq $count) 'Save failure did not roll back'
}finally{[IO.File]::SetAttributes($save,$originalAttributes)}
if($IsWindows){
 Add-Type -TypeDefinition 'public static class ModularSharingProbe14 { public static System.Threading.Tasks.Task Hold(string path) { var stream=new System.IO.FileStream(path,System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.Read); return System.Threading.Tasks.Task.Run(()=>{System.Threading.Thread.Sleep(45);stream.Dispose();}); } }'
 $sharing=[ModularSharingProbe14]::Hold($save)
 $retry=Place $rollback;$sharing.GetAwaiter().GetResult()
 Assert ($retry.Notice -eq 'Changed' -and (Total Planks) -eq $beforeCost-12) 'Transient rename lock did not retry atomically'
}
# Cached reads and permissions use the existing revision/plot rules.
$fresh=Request 40 (Block 0 0 0 0)
$cached=$type.GetMethod('Resolve').Invoke($store,[object[]]@([Lostshard.Protocol.BuildAction]40,(Block 0 0 0 0),[long]$fresh.Revision,$id,$actor,[Guid]::Empty,[Lostshard.Protocol.PlayerPose[]]@(),$false))
Assert ($null -eq $cached.Blocks) 'Unchanged revision resent module geometry'
$actor=Pose $id $base.X ($base.Y+.1) $base.Z
$claim=Request 4 (Block 0 0 0 0);Assert ($claim.Notice -eq 'Changed') "Plot claim failed: $($claim.Notice)"
$protectedCandidate=@([Lostshard.Protocol.ModularBuilding]::Attachments($base,[Lostshard.Protocol.BuildingKind]::Foundation,[Lostshard.Protocol.BuildingTier]::Wood))[2]
$outsider=[Guid]::NewGuid();$outsiderPose=Pose $outsider ($protectedCandidate.X-3.7) $base.Y ($protectedCandidate.Z-2.8)
$protected=Request 41 (Encode $protectedCandidate) $outsider $outsiderPose $true
Assert ($protected.Notice -eq 'Protected') 'Creative bypassed plot ownership'
$unowned=Request 43 (Block $wallModule.Id 0 0 0) $outsider $outsiderPose $true
Assert ($unowned.Notice -eq 'Protected') 'Foreign module upgrade allowed'
# Owning a replacement Plan must not block recovering other goods from a death bag.
$lootPosition=[Lostshard.Protocol.TravelPoint]::new($base.X,$base.Y,$base.Z)
$type.GetMethod('DropBelongings').Invoke($store,@($id,$lootPosition))
Assert ((Total BuildingPlan) -eq 0) 'Death retained carried Plan'
Grant buildingplan 1
$recovery=$type.GetMethod('Bank').Invoke($store,@($id,$lootPosition,[Lostshard.Protocol.CombatIntent]::RecoverGold))
Assert ($recovery -eq 'PurseRecovered' -and (Total Planks) -gt 0 -and (Total BuildingPlan) -eq 1) 'Replacement Plan blocked recovery of other goods'
$remainingLoot=$type.GetMethod('ReadVisibleLoot').Invoke($store,@($lootPosition))
Assert ($remainingLoot.Count -gt 0) 'Uncollected duplicate Plan was discarded'
foreach($parentKind in @('Roof','TriangleRoof')){
 foreach($childKind in @('Roof','TriangleRoof')){
  $parentRoof=[Lostshard.Protocol.BuildingModule]::new();$parentRoof.Kind=[Lostshard.Protocol.BuildingKind]$parentKind;$parentRoof.Y=4;$parentRoof.Yaw=30
  $options=@([Lostshard.Protocol.ModularBuilding]::Attachments($parentRoof,[Lostshard.Protocol.BuildingKind]$childKind,[Lostshard.Protocol.BuildingTier]::Wood))
  $legal=0
  foreach($option in $options){$intersection=$false;foreach($ph in [Lostshard.Protocol.ModularBuilding]::Hulls($parentRoof)){foreach($ch in [Lostshard.Protocol.ModularBuilding]::Hulls($option)){if($ph.Transform($parentRoof).Intersects($ch.Transform($option))){$intersection=$true}}};if(-not $intersection){$legal++}}
  Assert ($legal -gt 0) "No compatible nonintersecting $parentKind to $childKind roof edge"
 }
}
if($Matrix){
 $matrixCount=0
 foreach($kind in [Enum]::GetValues([Lostshard.Protocol.BuildingKind])){
  foreach($tier in [Enum]::GetValues([Lostshard.Protocol.BuildingTier])){
   $save=Join-Path $folder ('matrix-'+$kind+'-'+$tier+'-'+[Guid]::NewGuid().ToString('N')+'.json');$store=Open-Store
   Grant buildingplan 1;Grant planks;Grant stoneblocks;Grant iron
   $seed=$base.Copy();$seed.Parent=0;$seed.Id=0;$seed.Tier=[Lostshard.Protocol.BuildingTier]::Wood
   if($kind -in @('Foundation','TriangleFoundation')){$seed.Kind=$kind;$seed.Tier=$tier;$reply=Place $seed}
   else {
    $reply=Place $seed;Assert ($reply.Notice -eq 'Changed') "Matrix foundation $kind $tier : $($reply.Notice)";$parent=@(Modules $reply)[0]
    $parentKind=switch($kind){'Door'{'Doorway'} 'DoubleDoor'{'DoubleDoorway'} 'WindowBars'{'WindowWall'} {$_ -in @('Floor','TriangleFloor','Roof','TriangleRoof','Gable','Beam')}{'Wall'} default {$null}}
    if($parentKind){$prerequisite=@([Lostshard.Protocol.ModularBuilding]::Attachments($parent,[Lostshard.Protocol.BuildingKind]$parentKind,[Lostshard.Protocol.BuildingTier]::Wood))[0];$reply=Place $prerequisite;Assert ($reply.Notice -eq 'Changed') "Matrix prerequisite $kind : $($reply.Notice)";$parent=@(Modules $reply|Sort-Object Id -Descending)[0]}
    Grant planks
    $candidate=@([Lostshard.Protocol.ModularBuilding]::Attachments($parent,$kind,$tier))[0];Assert ($null -ne $candidate) "No socket for $kind"
    $reply=Place $candidate
   }
   Assert ($reply.Notice -eq 'Changed') "Matrix $kind $tier : $($reply.Notice)"
   if($kind -eq 'TriangleFoundation' -and $tier -eq 'Wood'){
    $triangleRoot=@(Modules $reply)[0]
    $walls=@([Lostshard.Protocol.ModularBuilding]::Attachments($triangleRoot,[Lostshard.Protocol.BuildingKind]::Wall,[Lostshard.Protocol.BuildingTier]::Wood))
    $firstWall=Place $walls[0];Assert ($firstWall.Notice -eq 'Changed') 'First triangle wall failed'
    $secondWall=Place $walls[1];Assert ($secondWall.Notice -eq 'Changed') "60-degree wall joint failed: $($secondWall.Notice)"
   }
   if($kind -eq 'Railing'){
    $cornerRail=@([Lostshard.Protocol.ModularBuilding]::Attachments($parent,[Lostshard.Protocol.BuildingKind]::Railing,$tier))[1]
    $cornerReply=Place $cornerRail;Assert ($cornerReply.Notice -eq 'Changed') "Railing corner $tier failed: $($cornerReply.Notice)"
   }
   if($kind -eq 'Pillar'){
    $adjoiningWall=@([Lostshard.Protocol.ModularBuilding]::Attachments($parent,[Lostshard.Protocol.BuildingKind]::Wall,[Lostshard.Protocol.BuildingTier]::Wood))[0]
    $jointReply=Place $adjoiningWall;Assert ($jointReply.Notice -eq 'Changed') "Pillar/wall joint $tier failed: $($jointReply.Notice)"
   }
   $matrixCount++
  }
 }
 Write-Output "PASS: $matrixCount piece/tier placement combinations."
}
[pscustomobject]@{result='PASS';checks='Plan crafting/debits, duplicate rejection, wood/stone/metal upgrade, doors/occupant safety, corner walls, separate inserts, triangle edge, support, save/reload and shared rules';modules=$count;save=$save}|ConvertTo-Json
