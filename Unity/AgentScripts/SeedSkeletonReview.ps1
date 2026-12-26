$ErrorActionPreference='Stop'
$root='C:/Users/User/Desktop/Lostshard-Conflict-Unity'
$serverId=[int](Get-Content "$root/_codex_build/skeleton-phase/server.pid")
$p=Get-CimInstance Win32_Process -Filter "ProcessId = $serverId"
if($p.CommandLine -notlike '*skeleton-phase/server/Lostshard.Server.dll*review-world.json*'){throw 'Expected skeleton review server changed.'}
Stop-Process -Id $serverId
Add-Type -Path "$root/_codex_build/skeleton-phase/server/Lostshard.Protocol.dll"
$a=[Reflection.Assembly]::LoadFrom("$root/_codex_build/skeleton-phase/server/Lostshard.Server.dll")
$type=$a.GetType('ConstructionStore',$true);$lawType=$a.GetType('LawState',$true)
[string]$save="$root/_codex_build/skeleton-phase/review-world.json";$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration])
$store=$type.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($save,$world))
foreach($entry in @(@('74bb5145-3485-45cf-a6ec-fec3a1c00005',5,$false),@('74bb5145-3485-45cf-a6ec-fec3a1c00010',0,$true))){
 $public=[Lostshard.Protocol.PlayerIdentity]::PublicId([Guid]$entry[0])
 $law=[Activator]::CreateInstance($lawType,[object[]]@([byte]$entry[1],$false,$null,[DateTimeOffset]::UtcNow,[bool]$entry[2]))
 if(-not $type.GetMethod('SaveLaw').Invoke($store,@($public,$law))){throw 'Could not seed isolated reputation test profile'}
}
$run=Start-Process dotnet -ArgumentList @('_codex_build/skeleton-phase/server/Lostshard.Server.dll','--world-seed','317','--save','_codex_build/skeleton-phase/review-world.json') -WorkingDirectory $root -WindowStyle Hidden -RedirectStandardOutput "$root/_codex_build/skeleton-phase/server.stdout.log" -RedirectStandardError "$root/_codex_build/skeleton-phase/server.stderr.log" -PassThru
$run.Id|Set-Content "$root/_codex_build/skeleton-phase/server.pid"
'Prepared separate gray-five and permanent-red-zero test profiles.'
