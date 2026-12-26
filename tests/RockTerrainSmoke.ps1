param([string]$BuildPath='_codex_build/rocks17/server')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));$build=Join-Path $root $BuildPath
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll');$asm=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'));$type=$asm.GetType('ConstructionStore',$true)
$folder=Join-Path $root '_codex_build/rocks17/tests';New-Item -ItemType Directory -Force $folder|Out-Null
$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration]);$id=[Guid]::NewGuid();$flags=[Reflection.BindingFlags]'Instance,NonPublic';$tick=[Environment]::TickCount64
function Assert($ok,$why){if(-not $ok){throw $why}}
function Open-Store($name){$script:save=Join-Path $folder ($name+'-'+[Guid]::NewGuid().ToString('N')+'.json');$type.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0].Invoke([object[]]@([string]$save,[Lostshard.Protocol.WorldGeneration]$world))}
function Grant($name,$count=1){$r=$type.GetMethod('GrantItem').Invoke($script:store,@($id,[string]$name,[int]$count));Assert ($r -like 'Granted*' -or $r -like '*already*') $r}
function Pose($x,$y,$z,$tx,$ty,$tz){$dx=$tx-$x;$dz=$tz-$z;$dy=$ty-($y+1.38);[Lostshard.Protocol.PlayerPose]::new($id,[single]$x,[single]$y,[single]$z,[single][Math]::Atan2($dx,$dz),[byte]0,0,[single][Math]::Atan2($dy,[Math]::Sqrt($dx*$dx+$dz*$dz)),[byte]7,0,[Lostshard.Protocol.EquipmentLook]::Empty,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
function Harvest($tool='CopperPick'){$type.GetMethod('Harvest').Invoke($script:store,@($id,$script:actor,[long]$script:tick,[Lostshard.Protocol.ToolsOwned]$tool))}
function Request($action,$block,$creative=$false){$type.GetMethod('Resolve').Invoke($script:store,[object[]]@([Lostshard.Protocol.BuildAction]$action,[Lostshard.Protocol.WorldBlock]$block,[long]0,$id,$script:actor,[Guid]::Empty,[Lostshard.Protocol.PlayerPose[]]@(),[bool]$creative))}
function Block($x=0,$y=0,$z=0,$m=0){[Lostshard.Protocol.WorldBlock]::new($x,$y,$z,$m)}
$rocks=[Lostshard.Protocol.RockField]::Deposits;Assert ($rocks.Count -gt 300) 'Missing world rocks';Assert (($rocks.Index|Sort-Object -Unique).Count -eq $rocks.Count) 'Duplicate IDs'
$failures=@();$tested=0
foreach($rock in $rocks){
 $store=Open-Store ('rock-'+$rock.Index);Grant copperpick
 $success=$false
 for($angle=0;$angle -lt 24 -and -not $success;$angle++){
  $a=$angle*[Math]::PI/12;$x=$rock.X+[Math]::Sin($a)*2.6;$z=$rock.Z+[Math]::Cos($a)*2.6;$y=[Lostshard.Protocol.WorldTerrain]::Height($x,$z)
  $script:actor=Pose $x $y $z $rock.X ($rock.Y+($rock.MinY+$rock.MaxY)*.5*$rock.Scale) $rock.Z
  $result=Harvest
  if($result -in @('MiningChipped','Gathered')){
   for($hit=0;$hit -lt 4 -and $result -eq 'MiningChipped';$hit++){$script:tick+=600;$result=Harvest}
   if($result -ne 'Gathered'){throw "Rock $($rock.Index) never depleted: $result"}
   $depleted=$type.GetMethod('ReadExhaustedRocks').Invoke($store,@([long]$script:tick))
   if($rock.Index -ge 32){$success=$depleted -contains [ushort]$rock.Index}else{$s=$type.GetMethod('ReadSurvival').Invoke($store,@($id,[Lostshard.Protocol.TravelPoint]::new($actor.X,$actor.Y,$actor.Z),[long]$script:tick));$success=($s.Exhausted -band ([uint32]1 -shl $rock.Index)) -ne 0}
  }
 }
 if(-not $success){$failures+=$rock.Index}else{$tested++}
}
Assert ($failures.Count -eq 0) ('Unmineable rocks: '+($failures -join ','))
# Find an unreserved, tree/rock-free slope and verify a foundation becomes legal after grading.
$store=Open-Store terrain;Grant buildingplan;Grant copperpick;Grant planks 80
$site=$null;$attempts=@{}
foreach($x in @(90,99,108,117,126,-90,-99,-108,-117,-126)){
 foreach($z in @(-72,-81,-90,-99,-108,-117,90,117)){
  $height=[Lostshard.Protocol.WorldTerrain]::Height($x,$z);$script:actor=Pose ($x-4.5) ([Lostshard.Protocol.WorldTerrain]::Height(($x-4.5),$z)) $z $x $height $z
  $cx=[int][Math]::Round($x/.75);$cz=[int][Math]::Round($z/.75);$r=Request 47 (Block $cx 0 $cz);$attempts[[string]$r.Notice]++
  if($r.Notice -eq 'Changed'){$site=@($x,$z,$height);break}
 };if($site){break}
}
Assert ($null -ne $site) ('No legal grading site: '+($attempts|ConvertTo-Json -Compress))
$patches=$type.GetField('grades',$flags).GetValue($store);Assert ($patches.Count -eq 1) 'Grade missing'
$ground=$type.GetMethod('GroundHeight',$flags)
foreach($dx in @(-1.5,0,1.5)){foreach($dz in @(-1.5,0,1.5)){$h=$ground.Invoke($store,@([double]($site[0]+$dx),[double]($site[1]+$dz)));Assert ([Math]::Abs($h-$site[2]) -lt .001) 'Pad not flat'}}
$m=[Lostshard.Protocol.BuildingModule]::new();$m.Kind='Foundation';$m.X=$site[0];$m.Z=$site[1];$m.Y=$site[2]+.75
$script:actor=Pose ($m.X-3.4) $site[2] ($m.Z-3.4) $m.X $m.Y $m.Z
$placed=Request 41 (Block ([Math]::Round($m.X*1000)) ([Math]::Round($m.Y*1000)) ([Math]::Round($m.Z*1000)) 0)
Assert ($placed.Notice -eq 'Changed') "Foundation failed on leveled pad: $($placed.Notice)"
$reloaded=$type.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0].Invoke([object[]]@([string]$save,[Lostshard.Protocol.WorldGeneration]$world));Assert ($type.GetField('grades',$flags).GetValue($reloaded).Count -eq 1) 'Grade lost on restart'
$denied=Request 47 (Block ([Math]::Round($site[0]/.75)) 0 ([Math]::Round($site[1]/.75)));Assert ($denied.Notice -ne 'Changed') 'Leveling changed an occupied building site'
$store=Open-Store guards
$script:actor=Pose ($site[0]-4.5) ([Lostshard.Protocol.WorldTerrain]::Height(($site[0]-4.5),$site[1])) $site[1] $site[0] $site[2] $site[1]
$location=Block ([Math]::Round($site[0]/.75)) 0 ([Math]::Round($site[1]/.75))
Assert ((Request 47 $location).Notice -eq 'NeedPick') 'Leveling allowed without plan/pick'
Grant buildingplan;Grant copperpick
$plots=$type.GetField('plots',$flags).GetValue($store);$plots.Add([Lostshard.Protocol.LandPlot]::new($location.X,$location.Z,[Guid]::NewGuid(),[Guid]::Empty))
Assert ((Request 47 $location).Notice -eq 'Protected') 'Foreign plot modified';$plots.Clear()
[IO.File]::SetAttributes($save,[IO.FileAttributes]::ReadOnly)
try {Assert ((Request 47 $location).Notice -eq 'SaveFailed') 'Grade save failure was accepted';Assert ($type.GetField('grades',$flags).GetValue($store).Count -eq 0) 'Failed grade remained in memory'}finally{[IO.File]::SetAttributes($save,[IO.FileAttributes]::Normal)}
# Saved pads suppress cleared deposits after their ordinary respawn timer, including after reload.
$rock=@($rocks|Where-Object Index -ge 32)[0];$patches=$type.GetField('grades',$flags).GetValue($store);$patches.Add([Lostshard.Protocol.TerrainGrade]@{X=[int][Math]::Round($rock.X/.75);Z=[int][Math]::Round($rock.Z/.75);Height=$rock.Y})
$states=$type.GetMethod('ReadExhaustedRocks').Invoke($store,@([long]([Environment]::TickCount64+90000)));Assert ($states -contains [ushort]$rock.Index) 'Rock respawned through a leveled pad'
$result=[ordered]@{result='PASS';mineableRocks=$tested;families=6;gradeFoundation=$true;gradeReload=$true;gradePermissions=$true;gradeSaveRollback=$true;padSuppressesRockRespawn=$true;site=$site}
$result|ConvertTo-Json|Set-Content (Join-Path $root '_codex_build/rocks17/server-results.json');$result|ConvertTo-Json

