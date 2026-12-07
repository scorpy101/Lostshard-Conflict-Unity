$ErrorActionPreference = 'Stop'
$logRoot = Join-Path $PSScriptRoot 'Logs'
$buildRoot = Join-Path $PSScriptRoot '.launcher-build'
$checkpointRoot = Join-Path $PSScriptRoot 'Checkpoints'
$logFolder = Join-Path $logRoot ('{0:yyyy-MM-dd_HH-mm-ss.fff}-{1}' -f (Get-Date), $PID)
$summary = Join-Path $logFolder 'launcher.log'
$launchLock = $null

function Write-LauncherLog([string] $Message) {
    Add-Content -LiteralPath $summary -Value ('[{0:HH:mm:ss}] {1}' -f (Get-Date), $Message) -Encoding UTF8
}

function Build-GameProject([string] $Project, [string] $LogName) {
    Write-LauncherLog "Building $Project"
    $buildArguments = @('build', '--disable-build-servers', '--configuration', 'Release', '--artifacts-path', ('"' + $buildRoot + '"'), $Project)
    $build = Start-Process -FilePath $dotnet.Source -ArgumentList $buildArguments `
        -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $logFolder "$LogName.log") `
        -RedirectStandardError (Join-Path $logFolder "$LogName-errors.log")
    try {
        $null = $build.Handle
        # A lingering build worker must not keep the launcher waiting after dotnet exits.
        if (!$build.WaitForExit(90000)) {
            Stop-Process -InputObject $build -ErrorAction SilentlyContinue
            throw "The $LogName did not finish within 90 seconds."
        }
        if ($build.ExitCode -ne 0) {
            throw "The $LogName failed (exit code $($build.ExitCode))."
        }
    }
    finally { $build.Dispose() }
}

try {
    New-Item -ItemType Directory -Path $logRoot -Force | Out-Null
    $client = Join-Path $buildRoot 'bin\Lostshard.Preview\release\Lostshard.Preview.exe'
    try {
        $launchLock = [IO.File]::Open((Join-Path $logRoot 'desktop-launch.lock'), 'OpenOrCreate', 'Write', 'None')
    }
    catch [IO.IOException] {
        if (($_.Exception.HResult -band 65535) -ne 32) { throw }
        $running = Get-Process -Name 'Lostshard.Preview' -ErrorAction SilentlyContinue | Where-Object {
            $_.MainWindowHandle -ne 0 -and $_.Path -and ($_.Path -eq $client -or
                $_.Path.StartsWith($checkpointRoot + '\', [StringComparison]::OrdinalIgnoreCase))
        } | Select-Object -First 1
        if ($running) {
            (New-Object -ComObject WScript.Shell).AppActivate($running.Id) | Out-Null
        }
        return
    }
    New-Item -ItemType Directory -Path $logFolder -Force | Out-Null
    Write-LauncherLog 'Preparing Lostshard.'
    $env:LOSTSHARD_CHECKPOINT_MODE = $null
    try {
        $dotnet = Get-Command dotnet.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if (!$dotnet) {
            throw 'The .NET 10 SDK is required to build Lostshard from source.'
        }
        Build-GameProject 'server\Lostshard.Server.csproj' 'server-build'
        Build-GameProject 'preview\Lostshard.Preview.csproj' 'client-build'
        $env:LOSTSHARD_SOLO_SERVER = Join-Path $buildRoot 'bin\Lostshard.Server\release\Lostshard.Server.exe'
    }
    catch {
        if (!(Test-Path -LiteralPath $checkpointRoot -PathType Container)) { throw }
        $saved = Get-ChildItem -LiteralPath $checkpointRoot -Directory -Filter 'Playable-*' |
            Sort-Object Name -Descending | Where-Object {
                (Test-Path -LiteralPath (Join-Path $_.FullName 'desktop-fallback.ready') -PathType Leaf) -and
                (Test-Path -LiteralPath (Join-Path $_.FullName 'Lostshard.Preview.exe') -PathType Leaf) -and
                (Test-Path -LiteralPath (Join-Path $_.FullName 'server\Lostshard.Server.exe') -PathType Leaf)
            } | Select-Object -First 1
        if (!$saved) { throw }
        Write-LauncherLog ($_.Exception.Message + " Opening saved playtest $($saved.Name).")
        $client = Join-Path $saved.FullName 'Lostshard.Preview.exe'
        $env:LOSTSHARD_SOLO_SERVER = Join-Path $saved.FullName 'server\Lostshard.Server.exe'
        $env:LOSTSHARD_CHECKPOINT_MODE = '1'
    }
    Write-LauncherLog 'Opening the game window.'
    $game = Start-Process -FilePath $client -WorkingDirectory $PSScriptRoot -WindowStyle Normal -Wait -PassThru `
        -RedirectStandardOutput (Join-Path $logFolder 'game.log') `
        -RedirectStandardError (Join-Path $logFolder 'game-errors.log')
    Write-LauncherLog "Game exited with code $($game.ExitCode)."
    if ($game.ExitCode -ne 0) {
        throw "Lostshard closed unexpectedly (exit code $($game.ExitCode))."
    }
}
catch {
    $problem = $_
    try { Write-LauncherLog ($problem | Out-String) } catch { }
    Add-Type -AssemblyName System.Windows.Forms
    $location = if (Test-Path -LiteralPath $summary) { "Logs for this launch:`n$logFolder" } else {
        "The launcher could not write logs in:`n$logRoot"
    }
    [System.Windows.Forms.MessageBox]::Show(
        "$($problem.Exception.Message)`n`n$location", 'Lostshard', 'OK', 'Error') | Out-Null
    exit 1
}
finally {
    if ($launchLock) { $launchLock.Dispose() }
}
