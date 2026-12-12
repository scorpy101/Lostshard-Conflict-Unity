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
Move-Item -LiteralPath $staging -Destination $destination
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
