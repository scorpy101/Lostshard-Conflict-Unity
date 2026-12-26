$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/movement-sync/checks'
& dotnet build (Join-Path $root 'server/Lostshard.Server.csproj') -o $build -v:q
if($LASTEXITCODE-ne 0){throw 'Build failed'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
$a=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'));$type=$a.GetType('ConstructionStore',$true);$rt=$a.GetType('PresenceRoster',$true)
[string]$save=Join-Path $build ('owner-preview-'+[Guid]::NewGuid().ToString('N')+'.json');$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration])
$store=$type.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($save,$world))
$script:tick=[long]1000;$clock=[Func[long]]{return $script:tick}
function NewRoster{$rt.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($store,$clock,[int][Lostshard.Protocol.ClanRules]::ClaimSeconds,$null,$null,$null))}
function Assert($v,$message){if(-not $v){throw $message}}
function Pose([Guid]$id,[single]$z){[Lostshard.Protocol.PlayerPose]::new($id,[single]110,[single]25,$z,[single]0,[byte]0,[int]0,[single]0,[byte]0,[int]0,[Lostshard.Protocol.EquipmentLook]::Empty,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
$owner=[Guid]::NewGuid();$guest=[Guid]::NewGuid();$opPose=Pose $owner 110;$guestPose=Pose $guest 112
$public=[Lostshard.Protocol.PlayerIdentity]::PublicId($owner);$ids=[Collections.Generic.List[Guid]]::new();$ids.Add($public)
$script:roster=NewRoster;$rt.GetMethod('ConfigureOwners').Invoke($roster,[object[]](,$ids))|Out-Null
function Exchange($pose,$intent,$text=''){$rt.GetMethod('Exchange').Invoke($script:roster,@($pose,[Enum]::ToObject([Lostshard.Protocol.CombatIntent],[byte]$intent),$text))}
$none=[byte][Lostshard.Protocol.CombatIntent]::None;$command=[byte][Lostshard.Protocol.CombatIntent]::Operator
$reply=Exchange $guestPose $command '/testmurders 10';Assert (-not $reply.Combat.IsOperator -and $reply.Combat.Murders-eq 0 -and $reply.Combat.OperatorReply-like '*permission*') 'Non-owner preview accepted'
foreach($count in @(0,4,5,9,10,20)){
 $reply=Exchange $opPose $command "/testmurders $count"
 Assert ($reply.Combat.IsOperator -and $reply.Combat.Murders-eq $count) "Owner count $count failed"
 $view=Exchange $guestPose $none
 $op=@($view.Players|Where-Object {$_.Id-eq $public})[0]
 $expected=if($count-lt 5){0}elseif($count-lt 10){1}else{2}
 Assert ($op.Outfit-eq $expected -and [int]$op.Alignment-eq $expected) "Remote preview $count failed"
 Assert ($type.GetMethod('ReadLaw').Invoke($store,@($public)).Murders-eq 0) 'Preview changed saved law'
}
$reply=Exchange $opPose $command '/testmurders 256';Assert ($reply.Combat.OperatorReply-like '*0*255*') 'Out-of-range count not rejected'
$reply=Exchange $opPose $command '/testmurders clear';Assert ($reply.Combat.Murders-eq 0 -and [int]$reply.Combat.Alignment-eq 0) 'Clear failed'
Exchange $opPose $command '/testmurders 10'|Out-Null;$script:tick+=3000;$reply=Exchange $opPose $none
Assert ($reply.Combat.Murders-eq 0 -and [int]$reply.Combat.Alignment-eq 0) 'Reconnect retained preview'
# A legitimately permanent-red owner must recover their actual red status after a blue preview.
$lawType=$a.GetType('LawState',$true);$law=[Activator]::CreateInstance($lawType,[object[]]@([byte]0,$false,$null,[DateTimeOffset]::UtcNow,$true))
Assert ($type.GetMethod('SaveLaw').Invoke($store,@($public,$law))) 'Actual red fixture save failed'
$script:roster=NewRoster;$rt.GetMethod('ConfigureOwners').Invoke($roster,[object[]](,$ids))|Out-Null
$reply=Exchange $opPose $command '/testmurders 0';Assert ([int]$reply.Combat.Alignment-eq 0) 'Blue preview of actual red failed'
$reply=Exchange $opPose $command '/testmurders clear';Assert ([int]$reply.Combat.Alignment-eq 2) 'Preview cleared actual permanent red'
'PASS: server owner allowlist, non-owner rejection, preview boundaries and remote projection, validation, no saved law edits, clear/reconnect and actual permanent-red preservation.'
