$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/skeleton-phase/checks'
& dotnet build (Join-Path $root 'server/Lostshard.Server.csproj') -c Release -o $build -v:q
if($LASTEXITCODE -ne 0){throw 'Build failed'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
function Assert($value,$message){if(-not $value){throw $message}}
$utc=[DateTimeOffset]::Parse('2026-12-25T12:00:00Z')
function Progress([byte]$count,[bool]$red,$at){[Lostshard.Protocol.MurderProgress]::new($count,$red,$at)}
foreach($count in 0..4){Assert ([Lostshard.Protocol.MurderRules]::Appearance($count,$false)-eq 0) 'Blue boundary failed'}
foreach($count in 5..9){Assert ([Lostshard.Protocol.MurderRules]::Appearance($count,$false)-eq 1) 'Gray boundary failed'}
Assert ([Lostshard.Protocol.MurderRules]::Appearance(10,$false)-eq 2) 'Red boundary failed'
$p=[Lostshard.Protocol.MurderRules]::Advance((Progress 5 $false $utc),$utc.AddHours(23.99));Assert ($p.Count-eq 5) 'Premature daily decay'
$p=[Lostshard.Protocol.MurderRules]::Advance((Progress 5 $false $utc),$utc.AddDays(1));Assert ($p.Count-eq 4) 'Daily decay missing'
$p=[Lostshard.Protocol.MurderRules]::Advance((Progress 9 $false $utc),$utc.AddHours(65));Assert ($p.Count-eq 7 -and $p.DecayAt-eq $utc.AddDays(2)) 'Fractional day carry lost'
$p=[Lostshard.Protocol.MurderRules]::Add((Progress 9 $false $utc),$utc.AddHours(1));Assert ($p.Count-eq 10 -and $p.PermanentRed) 'Tenth murder not permanent red'
$p=[Lostshard.Protocol.MurderRules]::Advance($p,$utc.AddDays(90));Assert ($p.Count-eq 0 -and $p.PermanentRed) 'Red was lost after offline decay'
$p=[Lostshard.Protocol.MurderRules]::Add($p,$utc.AddDays(91));Assert ($p.Count-eq 1 -and $p.PermanentRed) 'Permanent red reset with new count'
$p=[Lostshard.Protocol.MurderRules]::Advance((Progress 8 $false $null),$utc);Assert ($p.Count-eq 8 -and $p.DecayAt-eq $utc) 'Legacy save anchor failed'
$p=[Lostshard.Protocol.MurderRules]::Advance((Progress 12 $false $null),$utc);Assert ($p.PermanentRed) 'Legacy high-murder migration failed'
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $build 'Lostshard.Server.dll'))
$type=$assembly.GetType('ConstructionStore',$true);$lawType=$assembly.GetType('LawState',$true)
$save=[string](Join-Path $build ('reputation-'+[Guid]::NewGuid().ToString('N')+'.json'))
$world=[Activator]::CreateInstance([Lostshard.Protocol.WorldGeneration]);$id=[Guid]::NewGuid()
function OpenStore{$type.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke([object[]]@($save,$world))}
$store=OpenStore
$law=[Activator]::CreateInstance($lawType,[object[]]@([byte]10,$false,$null,[DateTimeOffset]::UtcNow.AddDays(-2.2),$false))
Assert ($type.GetMethod('SaveLaw').Invoke($store,@($id,$law))) 'Save law failed'
$read=$type.GetMethod('ReadLaw').Invoke($store,@($id));Assert ($read.Murders-eq 8 -and $read.PermanentRed) 'Stored offline decay or red migration failed'
$store=OpenStore;$read=$type.GetMethod('ReadLaw').Invoke($store,@($id));Assert ($read.Murders-eq 8 -and $read.PermanentRed) 'Reload lost reputation'
$empty=[Activator]::CreateInstance($lawType)
Assert ($type.GetMethod('SaveLaw').Invoke($store,@($id,$empty))) 'Atonement-style save failed'
$read=$type.GetMethod('ReadLaw').Invoke($store,@($id));Assert ($read.PermanentRed) 'Atonement/reset cleared permanent red'
'PASS: thresholds, 24-hour/offline decay, partial-day carry, permanent-red latch, legacy migration, persisted reload and reset protection.'
