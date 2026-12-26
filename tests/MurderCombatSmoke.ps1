$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));$build=Join-Path $root '_codex_build/skeleton-phase/checks'
& dotnet build (Join-Path $root 'server/Lostshard.Server.csproj') -c Release -o $build -v:q
if($LASTEXITCODE-ne 0){throw 'Build failed'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll');$a=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'))
$storeType=$a.GetType('ConstructionStore',$true);$rosterType=$a.GetType('PresenceRoster',$true)
[string]$save=Join-Path $build ('murder-flow-'+[Guid]::NewGuid().ToString('N')+'.json');$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration])
$store=$storeType.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($save,$world))
$script:tick=[long]1000;$clock=[Func[long]]{return $script:tick}
function NewRoster{$rosterType.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($store,$clock,[int][Lostshard.Protocol.ClanRules]::ClaimSeconds,$null,$null,$null))}
function Pose([Guid]$id,[single]$z,[single]$pitch){[Lostshard.Protocol.PlayerPose]::new($id,[single]110,[single]25,$z,[single]0,[byte]0,[int]0,$pitch,[byte]0,[int]0,[Lostshard.Protocol.EquipmentLook]::Empty,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
function Exchange($pose,$intent){$rosterType.GetMethod('Exchange').Invoke($script:roster,@($pose,[Enum]::ToObject([Lostshard.Protocol.CombatIntent],[byte]$intent),''))}
function Assert($value,$message){if(-not $value){throw $message}}
$attackerId=[Guid]::NewGuid();$victimId=[Guid]::NewGuid();$attackPose=Pose $attackerId 110 ([single][math]::Atan2(-.62,1));$victimPose=Pose $victimId 111 0
$roster=NewRoster;Exchange $attackPose 0|Out-Null;Exchange $victimPose 0|Out-Null
$players=[System.Collections.IDictionary]$rosterType.GetField('players',[Reflection.BindingFlags]'NonPublic,Instance').GetValue($roster)
$victim=$players[$victimId];$fighterType=$victim.GetType()
for($kill=1;$kill-le 10;$kill++){
 $script:tick+=600
 $fighterType.GetField('Health').SetValue($victim,[single]1);$fighterType.GetField('Respawn').SetValue($victim,[Lostshard.Protocol.RespawnSite]::None);$fighterType.GetField('ReadyAt').SetValue($victim,[long]0)
 Exchange $victimPose 0|Out-Null
 $reply=Exchange $attackPose ([byte][Lostshard.Protocol.CombatIntent]::Punch)
 Assert ($reply.Combat.Murders-eq $kill) "Normal combat did not count murder $kill (notice $($reply.Combat.Notice), health $($victim.Health))"
 Assert ([Lostshard.Protocol.MurderRules]::Appearance($reply.Combat.Murders,($reply.Combat.Alignment-eq [Lostshard.Protocol.Alignment]::Outlaw))-eq $(if($kill-lt 5){0}elseif($kill-lt 10){1}else{2})) "Appearance boundary wrong at murder $kill"
}
Assert ($reply.Combat.Alignment-eq [Lostshard.Protocol.Alignment]::Outlaw) 'Tenth actual kill did not become murderer'
$roster=NewRoster;$reply=Exchange $attackPose 0
Assert ($reply.Combat.Murders-eq 10 -and $reply.Combat.Alignment-eq [Lostshard.Protocol.Alignment]::Outlaw) 'Reconnect lost actual murder reputation'
'PASS: ten lethal attacks through normal PresenceRoster combat, per-kill count, blue/gray/red boundaries, permanent red and reconnect persistence.'
