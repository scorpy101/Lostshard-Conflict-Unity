param([string]$BuildRoot='_codex_build/modular-building14')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$folder=Join-Path $root $BuildRoot
$player=Join-Path $folder 'player/Lostshard.exe'
$log=Join-Path $folder 'standalone-startup.log'
$playerInfo=[Diagnostics.ProcessStartInfo]::new($player)
$playerInfo.UseShellExecute=$false;$playerInfo.CreateNoWindow=$true;$playerInfo.WindowStyle='Hidden'
$playerInfo.RedirectStandardOutput=$true
$playerInfo.WorkingDirectory=Split-Path $player
foreach($arg in @('-batchmode','-nographics','-quit','-logFile',$log)){$playerInfo.ArgumentList.Add($arg)}
$testPlayer=[Diagnostics.Process]::Start($playerInfo)
$stdout=$testPlayer.StandardOutput.ReadToEndAsync()
try{$exitedNormally=$testPlayer.WaitForExit(8000);if($exitedNormally -and $testPlayer.ExitCode -ne 0){throw "Player startup exit $($testPlayer.ExitCode)"}}
finally{if(-not $testPlayer.HasExited){$testPlayer.Kill();$testPlayer.WaitForExit()};$testPlayer.Dispose()}
$text=[IO.File]::ReadAllText($log)
if($text -match 'NullReferenceException|MissingReferenceException|TypeLoadException|ArgumentException|error CS[0-9]|Shader error'){throw 'Runtime startup error in standalone log'}
if($text -notmatch 'Loaded All Assemblies' -or $text -notmatch 'PhysX'){throw 'Standalone did not finish assembly/physics initialization'}
$server=Join-Path $folder 'player/Server/Lostshard.Server.dll'
$serverInfo=[Diagnostics.ProcessStartInfo]::new('dotnet')
$serverInfo.UseShellExecute=$false;$serverInfo.CreateNoWindow=$true;$serverInfo.WindowStyle='Hidden'
$serverInfo.RedirectStandardInput=$true;$serverInfo.RedirectStandardOutput=$true;$serverInfo.RedirectStandardError=$true
$serverInfo.WorkingDirectory=$folder
foreach($arg in @($server,'--solo-host',[Guid]::NewGuid().ToString(),'--save',(Join-Path $folder ('packaged-smoke-'+[Guid]::NewGuid().ToString('N')+'.json')),'--world-seed','317')){$serverInfo.ArgumentList.Add($arg)}
$testServer=[Diagnostics.Process]::Start($serverInfo)
try{
 $portTask=$testServer.StandardOutput.ReadLineAsync()
 if(-not $portTask.Wait(12000)){throw 'Packaged solo server did not announce a port'}
 $port=0;if(-not [int]::TryParse($portTask.Result,[ref]$port) -or $port -lt 1 -or $port -gt 65535){throw "Packaged solo server failed: $($testServer.StandardError.ReadToEnd())"}
 $testServer.StandardInput.Close()
 if(-not $testServer.WaitForExit(12000) -or $testServer.ExitCode -ne 0){throw 'Packaged solo server did not shut down cleanly'}
}finally{if(-not $testServer.HasExited){$testServer.Kill();$testServer.WaitForExit()};$testServer.Dispose()}
$result=[ordered]@{result='PASS';headlessPlayerStartup=$true;testPlayerStopped=(-not $exitedNormally);packagedSoloServer=$true;port=$port;graphicalGameplayTested=$false}
$result|ConvertTo-Json|Set-Content (Join-Path $folder 'player-smoke-results.json')
$result|ConvertTo-Json
