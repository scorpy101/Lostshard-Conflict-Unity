param([string]$SavePath = '')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$reviewFolder=Join-Path $root '_codex_build/wildlife-feedback17'
$player=Join-Path $reviewFolder 'player/Lostshard.exe'
$server=Join-Path $reviewFolder 'server/Lostshard.Server.dll'
if(-not(Test-Path -LiteralPath $player)){throw 'The Windows build is not ready yet. Open the Unity playtest in the meantime.'}
if(-not(Test-Path -LiteralPath $server)){throw 'The authored playtest server build is missing.'}
if([string]::IsNullOrWhiteSpace($SavePath)){$SavePath=Join-Path $reviewFolder 'review-world.json'}
$listener=Get-NetTCPConnection -LocalPort 26490 -State Listen -ErrorAction SilentlyContinue
if($listener){
    $process=Get-CimInstance Win32_Process -Filter "ProcessId = $($listener.OwningProcess)"
    if($process.CommandLine.IndexOf($server,[StringComparison]::OrdinalIgnoreCase) -lt 0){
        throw 'Another server is using port 26490. Stop that server before launching this review world.'
    }
    if($process.CommandLine.IndexOf([IO.Path]::GetFullPath($SavePath),[StringComparison]::OrdinalIgnoreCase) -lt 0){throw 'The running review server uses a different save. Stop it before choosing another review world.'}
}else{
    $arguments=@(('"'+$server+'"'),'--world-seed','317','--save',('"'+[IO.Path]::GetFullPath($SavePath)+'"'))
    $ownerFile=Join-Path $root '_codex_build/movement-sync/owner-public-id.txt'
    if(Test-Path -LiteralPath $ownerFile){$arguments+=@('--owner-public-id',([IO.File]::ReadAllText($ownerFile).Trim()))}
    $reviewOwner=Join-Path $reviewFolder 'review-public-id.txt'
    if(Test-Path -LiteralPath $reviewOwner){$arguments+=@('--owner-public-id',([IO.File]::ReadAllText($reviewOwner).Trim()))}
    Start-Process -FilePath dotnet -ArgumentList $arguments -WorkingDirectory $root -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $reviewFolder 'launcher-server.stdout.log') `
        -RedirectStandardError (Join-Path $reviewFolder 'launcher-server.stderr.log') | Out-Null
}
Start-Process -FilePath $player -WorkingDirectory (Split-Path $player)
