param([Parameter(Mandatory)][string]$Output, [switch]$Network, [switch]$Combat, [switch]$Punch, [switch]$Sparring, [switch]$Law, [switch]$Plots, [switch]$Travel, [switch]$Vendor, [switch]$Survival, [switch]$Digging, [switch]$Towns, [switch]$Wildlife, [switch]$Clans, [switch]$Rally, [switch]$Lan, [switch]$Interface, [switch]$Controls, [switch]$Recovery, [switch]$Doors, [switch]$Solo, [Alias("Wardrobe")][switch]$Species, [switch]$CharacterTour, [switch]$WildlifeRoster, [switch]$Landmarks, [switch]$Swimming, [switch]$ChaosHall, [switch]$Armor, [switch]$Light, [switch]$Storage, [switch]$HostMenu, [switch]$BankInteriors, [switch]$Cooking, [switch]$Underworld, [switch]$Screech, [switch]$Inventory, [switch]$Vault, [switch]$Justice, [switch]$OrderCrown, [switch]$MarketRow, [switch]$OutdoorSkills, [switch]$PlotShop, [switch]$SkillPractice, [switch]$Atlas, [switch]$Gate, [switch]$NoBuild, [string]$ArtifactsPath)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../preview'
if (!$NoBuild) {
    if ($ArtifactsPath) {
        dotnet build $project --artifacts-path $ArtifactsPath
    } else {
        dotnet build $project
    }
    if ($LASTEXITCODE -ne 0) { throw 'Preview build failed.' }
}
$env:LOSTSHARD_CAPTURE_FRAMES = Join-Path $env:TEMP ('lostshard-' + [guid]::NewGuid().ToString('N'))
$env:LOSTSHARD_CAPTURE_OUTPUT = $Output
$env:LOSTSHARD_CAPTURE_TOWNS = [int]$Towns.IsPresent
$env:LOSTSHARD_CAPTURE_WILDLIFE = [int]$Wildlife.IsPresent
$env:LOSTSHARD_CAPTURE_SPECIES = [int]($Species.IsPresent -or $CharacterTour.IsPresent)
$exe = if ($ArtifactsPath) {
    Join-Path $ArtifactsPath 'bin/Lostshard.Preview/debug/Lostshard.Preview.exe'
} else {
    Join-Path $project 'bin/Debug/net10.0-windows/Lostshard.Preview.exe'
}
if (!(Test-Path -LiteralPath $exe)) { throw 'Preview executable is missing. Build the preview first.' }
$mode = if ($MarketRow) { '--capture-market-row' }
elseif ($OutdoorSkills) { '--capture-outdoor-skills' }
elseif ($PlotShop) { '--capture-plot-shop' }
elseif ($SkillPractice) { '--capture-skill-practice' }
elseif ($Atlas) { '--capture-atlas' }
elseif ($Gate) { '--capture-gate' }
elseif ($OrderCrown) { '--capture-order-crown' }
elseif ($Justice) { '--capture-justice' }
elseif ($Vault) { '--capture-vault' }
elseif ($Inventory) { '--capture-inventory' }
elseif ($Screech) { '--capture-screech' }
elseif ($Underworld) { '--capture-underworld' }
elseif ($Cooking) { '--capture-cooking' }
elseif ($HostMenu) { '--capture-host' }
elseif ($Storage) { '--capture-storage' }
elseif ($Light) { '--capture-light' }
elseif ($Armor) { '--capture-armor' }
elseif ($ChaosHall) { '--capture-chaos-hall' }
elseif ($Swimming) { '--capture-swimming' }
elseif ($BankInteriors) { '--capture-bank-interiors' }
elseif ($Landmarks) { '--capture-landmarks' }
elseif ($WildlifeRoster) { '--capture-wildlife-roster' }
elseif ($Species) { '--capture-species' }
elseif ($CharacterTour) { '--capture-character-tour' }
elseif ($Solo) { '--capture-solo' }
elseif ($Doors) { '--capture-doors' }
elseif ($Recovery) { '--capture-recovery' }
elseif ($Controls) { '--capture-controls' }
elseif ($Network) { '--capture-network' }
elseif ($Combat) { '--capture-combat' }
elseif ($Punch) { '--capture-punch' }
elseif ($Sparring) { '--capture-sparring' }
elseif ($Law) { '--capture-law' }
elseif ($Plots) { '--capture-plots' }
elseif ($Travel) { '--capture-travel' }
elseif ($Vendor) { '--capture-vendor' }
elseif ($Survival) { '--capture-survival' }
elseif ($Digging) { '--capture-dig' }
elseif ($Towns) { '--capture-towns' }
elseif ($Wildlife) { '--capture-wildlife' }
elseif ($Clans) { '--capture-clans' }
elseif ($Rally) { '--capture-rally' }
elseif ($Lan) { '--capture-lan' }
elseif ($Interface) { '--capture-interface' }
else { '--capture' }
$captureError = "$env:LOSTSHARD_CAPTURE_FRAMES.stderr"
$run = Start-Process -FilePath $exe -ArgumentList @($mode, ('"' + $env:LOSTSHARD_CAPTURE_FRAMES + '"')) -WindowStyle Hidden -RedirectStandardError $captureError -Wait -PassThru
if ($run.ExitCode -ne 0) { throw "Preview capture failed ($($run.ExitCode)). $(Get-Content -LiteralPath $captureError -Raw)" }
Remove-Item -LiteralPath $captureError
@"
import os
from pathlib import Path
from PIL import Image, ImageChops, ImageSequence

source = Path(os.environ["LOSTSHARD_CAPTURE_FRAMES"])
output = Path(os.environ["LOSTSHARD_CAPTURE_OUTPUT"])
output.parent.mkdir(parents=True, exist_ok=True)
frames = [Image.open(p).convert("RGB") for p in sorted(source.glob("frame*.png"))]
assert len(frames) == 80
assert ImageChops.difference(frames[12], frames[-1]).getbbox()
samples = [(30, "scene"), (70, "later")]
if os.environ.get("LOSTSHARD_CAPTURE_TOWNS") == "1":
    samples = [(14, "scene"), (53, "later")]
elif os.environ.get("LOSTSHARD_CAPTURE_WILDLIFE") == "1":
    samples = [(17, "scene"), (48, "later")]
for index, suffix in samples:
    frames[index].save(output.with_name(f"{output.stem}-{suffix}.png"))
species = os.environ.get("LOSTSHARD_CAPTURE_SPECIES") == "1"
if species:
    sheet = Image.new("RGB", (1440, 810))
    for column, index in enumerate((10, 30, 50, 70)):
        sheet.paste(frames[index].resize((720, 405), Image.Resampling.LANCZOS),
                    (720 * (column % 2), 405 * (column // 2)))
    sheet.save(output.with_name(f"{output.stem}-grid.png"))
frames = [image.resize((800, 450)).quantize(colors=256 if species else 128) for image in frames]
frames[0].save(output, save_all=True, append_images=frames[1:],
               duration=[120, 130] * 40, loop=0)
with Image.open(output) as capture:
    assert sum(frame.info["duration"] for frame in ImageSequence.Iterator(capture)) == 10000
print(output)
"@ | python -
if ($LASTEXITCODE -ne 0) { throw 'GIF assembly failed.' }

$frames = (Resolve-Path -LiteralPath $env:LOSTSHARD_CAPTURE_FRAMES).Path
$temp = (Resolve-Path -LiteralPath $env:TEMP).Path.TrimEnd('\')
if ((Split-Path -Parent $frames) -eq $temp -and (Split-Path -Leaf $frames) -match '^lostshard-[a-f0-9]{32}$') {
    Remove-Item -LiteralPath $frames -Recurse
}
