[CmdletBinding()]
param(
    [string] $DestinationRoot = (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Lostshard-Conflict'),
    [switch] $DesktopShortcut
)

$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss.fff'
$root = [IO.Path]::GetFullPath($DestinationRoot)
$staging = Join-Path $root ".Publishing-$stamp"
$destination = Join-Path $root "Playtest-$stamp"
$changeLogPath = Join-Path $project 'CHANGELOG.md'
$changeLog = [IO.File]::ReadAllText($changeLogPath)
$newline = if ($changeLog.Contains("`r`n")) { "`r`n" } else { "`n" }
$pending = [regex]::Match($changeLog, '(?ms)^## Unreleased\r?\n(.*?)(?=^## |\z)')
if (!$pending.Success) { throw 'CHANGELOG.md needs an Unreleased section.' }
$notes = $pending.Groups[1].Value.Trim()
if ($notes.Length -eq 0) { $notes = '- Rebuilt the existing game.' }
$buildHeading = "## Playtest-$stamp"
$release = "## Unreleased$newline$newline$buildHeading$newline$newline$notes$newline$newline"
$updatedLog = $changeLog.Substring(0, $pending.Index) + $release + $changeLog.Substring($pending.Index + $pending.Length)
$arguments = @('publish', (Join-Path $project 'preview'), '-c', 'Release', '--disable-build-servers',
    '--artifacts-path', (Join-Path $project '.launcher-build/conflict-publish'), '-o', $staging)

dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw 'Conflict publish failed.' }
$serverArguments = @('publish', (Join-Path $project 'server'), '-c', 'Release', '--disable-build-servers',
    '--artifacts-path', (Join-Path $project '.launcher-build/conflict-publish'), '-o', (Join-Path $staging 'server'))
dotnet @serverArguments
if ($LASTEXITCODE -ne 0) { throw 'Conflict server publish failed.' }
foreach ($file in 'Lostshard.Preview.exe', 'Conflict/world.json', 'server/Lostshard.Server.exe') {
    if (!(Test-Path -LiteralPath (Join-Path $staging $file) -PathType Leaf)) {
        throw "The published game is missing $file."
    }
}
[IO.File]::WriteAllText((Join-Path $staging 'CHANGELOG.md'), $updatedLog)
Move-Item -LiteralPath $staging -Destination $destination
[IO.File]::WriteAllText($changeLogPath, $updatedLog)
$game = Join-Path $destination 'Lostshard.Preview.exe'

if ($DesktopShortcut) {
    $desktop = [Environment]::GetFolderPath('Desktop')
    # A colon in a Windows shortcut filename is interpreted as a stream separator.
    $filename = 'Lostshard - Conflict.lnk'
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut((Join-Path $desktop $filename))
    $shortcut.TargetPath = $game
    $shortcut.Arguments = ''
    $shortcut.WorkingDirectory = $destination
    $shortcut.IconLocation = "$game,0"
    $shortcut.Description = 'Launch Lostshard - Conflict'
    $shortcut.Save()
}
Write-Output $game
