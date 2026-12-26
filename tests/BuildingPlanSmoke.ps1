param([string]$BuildPath='_codex_build/world-feedback11/server')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=[IO.Path]::GetFullPath((Join-Path $root $BuildPath))
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'))
$type=$assembly.GetType('ConstructionStore',$true)
$folder=Join-Path $root '_codex_build/world-feedback11/tests'
New-Item -ItemType Directory -Path $folder -Force|Out-Null
$save=Join-Path $folder ('plans-'+[Guid]::NewGuid().ToString('N')+'.json')
$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration]);$id=[Guid]::NewGuid()
function Open-Store{$type.GetConstructors([Reflection.BindingFlags]'Instance,Public,NonPublic')[0].Invoke([object[]]@([string]$save,[Lostshard.Protocol.WorldGeneration]$world))}
function Assert($value,$why){if(-not $value){throw $why}}
function Pose($who,$x,$y,$z){[Lostshard.Protocol.PlayerPose]::new($who,[single]$x,[single]$y,[single]$z,0,[byte]0,0,0,[byte]0,0,[Lostshard.Protocol.EquipmentLook]::Empty,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
function Block($x,$y,$z,$m){[Lostshard.Protocol.WorldBlock]::new($x,$y,$z,$m)}
function Request($action,$block,$who=$id,$actor=$script:actor){$type.GetMethod('Resolve').Invoke($script:store,[object[]]@([Lostshard.Protocol.BuildAction]$action,[Lostshard.Protocol.WorldBlock]$block,[long]0,[Guid]$who,[Lostshard.Protocol.PlayerPose]$actor,[Guid]::Empty,[Lostshard.Protocol.PlayerPose[]]@(),$false))}
$store=Open-Store
# Select flat, unreserved ground through the actual validator rather than hard-coding a terrain seed assumption.
$origin=$null
foreach($x in @(123,-123,141,-141,105,-105)){
 foreach($z in @(-123,-105,-87,123,105)){
  $ground=[Lostshard.Protocol.WorldTerrain]::Height(($x+.5)*.75,($z+.5)*.75)
  if($ground -lt 0){continue}
  $y=[int][Math]::Floor($ground/.75)
  $script:actor=Pose $id ($x*.75-1) $ground (($z+1.5)*.75)
  $candidate=Block $x $y $z ([Lostshard.Protocol.BuildingPlan]::Encode(0,0,0))
  $probe=$type.GetMethod('Resolve').Invoke($store,[object[]]@([Lostshard.Protocol.BuildAction]11,[Lostshard.Protocol.WorldBlock]$candidate,[long]0,$id,[Lostshard.Protocol.PlayerPose]$actor,[Guid]::Empty,[Lostshard.Protocol.PlayerPose[]]@(),$true))
  if($probe.Notice -eq 'Changed'){$origin=$candidate;break}
 }
 if($null -ne $origin){break}
}
Assert ($null -ne $origin) 'No legal flat test site found.'
# Use a separate fresh store to test real material debits.
$save=Join-Path $folder ('plans-paid-'+[Guid]::NewGuid().ToString('N')+'.json');$store=Open-Store
foreach($entry in @(@('planks',64),@('glass',8),@('doors',2))){$reply=$type.GetMethod('GrantItem').Invoke($store,@($id,[string]$entry[0],[int]$entry[1]));Assert ($reply -like 'Granted*') $reply}
$x=$origin.X;$y=$origin.Y;$z=$origin.Z
$foundation=Request 11 $origin;Assert ($foundation.Notice -eq 'Changed') "Foundation failed: $($foundation.Notice)"
Assert ($foundation.Blocks.Count -eq 9) 'Foundation cell count wrong.'
$duplicate=Request 11 $origin;Assert ($duplicate.Notice -eq 'Invalid' -and $duplicate.Blocks.Count -eq 9) 'Overlapping plan partially placed.'
$doorway=Request 11 (Block $x ($y+1) $z ([Lostshard.Protocol.BuildingPlan]::Encode(2,0,0)));Assert ($doorway.Notice -eq 'Changed') "Doorframe failed: $($doorway.Notice)"
$door=Request 11 (Block $x ($y+1) $z ([Lostshard.Protocol.BuildingPlan]::Encode(6,0,0)));Assert ($door.Notice -eq 'Changed') "Crafted door failed: $($door.Notice)"
$leaf=@($door.Blocks|Where-Object {$_.Material -eq 40})[0]
$toggle=Request 10 $leaf;Assert ($toggle.Notice -eq 'Changed' -and @($toggle.Blocks|Where-Object {$_.Material -ge 40 -and $_.Material -le 51}).Count -eq 3) 'Tall door did not toggle all three sections.'
$close=Request 10 (Block $leaf.X $leaf.Y $leaf.Z 42)
Assert ($close.Notice -eq 'Changed') 'Tall door close failed.'
$count=$close.Blocks.Count
$poor=[Guid]::NewGuid();$poorPose=Pose $poor $actor.X $actor.Y $actor.Z
$reject=Request 11 (Block $x ($y+1) $z ([Lostshard.Protocol.BuildingPlan]::Encode(1,2,0))) $poor $poorPose
Assert ($reject.Notice -eq 'NeedMaterial' -and $reject.Blocks.Count -eq $count) 'Insufficient-material rejection was not atomic.'
$window=Request 11 (Block $x ($y+1) $z ([Lostshard.Protocol.BuildingPlan]::Encode(3,2,0)));Assert ($window.Notice -eq 'Changed') "Window failed: $($window.Notice)"
$roof=Request 11 (Block $x ($y+5) $z ([Lostshard.Protocol.BuildingPlan]::Encode(4,0,0)));Assert ($roof.Notice -eq 'Changed') "Roof failed: $($roof.Notice)"
$second=Request 11 (Block ($x+3) $y $z 0);Assert ($second.Notice -eq 'Changed') "Second foundation failed: $($second.Notice)"
$stairs=Request 11 (Block ($x+3) ($y+1) $z ([Lostshard.Protocol.BuildingPlan]::Encode(5,0,0)));Assert ($stairs.Notice -eq 'Changed') "Stairs failed: $($stairs.Notice)"
$savedCount=$stairs.Blocks.Count
$store=Open-Store;$reloaded=$type.GetMethod('Read').Invoke($store,@([long]0,[Lostshard.Protocol.BuildNotice]::None))
Assert ($reloaded.Blocks.Count -eq $savedCount) 'Modular construction did not reload.'
Assert ([IO.File]::ReadAllText((Join-Path $root 'protocol/BuildingPlan.cs')) -eq [IO.File]::ReadAllText((Join-Path $root 'Unity/Assets/Lostshard/Scripts/World/BuildingPlan.cs'))) 'Plan mirrors differ.'
[pscustomobject]@{result='PASS';checks='Atomic costs/rejection, snap cells, crafted three-section door toggle, window, roof, stairs, persistence and mirrored definitions';blocks=$savedCount;save=$save}|ConvertTo-Json
