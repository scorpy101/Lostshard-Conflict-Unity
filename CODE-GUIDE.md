# Working on Lostshard yourself

Lostshard runs on Windows and uses C# with the .NET 10 SDK. The playable client draws with WPF and `Viewport3D`. The server runs the same world rules for solo and multiplayer. Work in `Lostshard-Standalone`. The neighboring `Lostshard-Server` folder is the Minecraft project.

## Run, edit, and test

1. Open this folder in Visual Studio or VS Code with C# support. Check that PowerShell shows a .NET 10 SDK when you run `dotnet --list-sdks`.
2. Close any game you launched from these build folders before rebuilding. Use an unused profile to keep the test separate from your main character.
3. Change one small thing, build, play the part you changed, then check the diff. Build errors usually include a clickable file name and line number in the editor.

```powershell
dotnet build .\preview\Lostshard.Preview.csproj
dotnet build .\server\Lostshard.Server.csproj
.\Start-Preview.cmd --profile workshop
git status --short
git diff
```

Use **Play Solo** to test gameplay with the real server rules. The game launches a loopback server in the background for that world. Use **Host Server** to test a private LAN game. You can run a dedicated server separately with `.\Start-Server.cmd --operator workshop` after creating that profile. Add `--save` with a separate absolute file path to test against an isolated world. Use **Join local server** from a client with the matching operator profile. `/give self feather 5`, `/tp chaos`, and `/gamemode creative` are useful operator checks.

The desktop shortcut runs `Launch-Lostshard.vbs` and `Launch-Lostshard.ps1`. Open the newest dated folder in `Logs` for build output and runtime errors. `Start-Preview.cmd` shows the same kind of output in a terminal instead. The launcher builds from your current source, so take a checkpoint before starting a larger edit.

Run `.\tools\Publish-Playtest.ps1` for a standalone playable checkpoint under `Checkpoints`. Open the resulting `Lostshard.Preview.exe` directly. Keep its folder intact because the executable uses the neighboring files and bundled server. That copy runs without rebuilding your source and requires the .NET 10 Desktop Runtime on another Windows PC. Add `--profile workshop` when starting it from PowerShell to test separately from your usual profile.

If a desktop launch cannot build the current source, it opens the newest published checkpoint that supports fallback. The game calls this **Saved playtest** and uses a separate profile and saves. The build failure remains in the latest startup log.

## Where to make changes

| Area | Start here |
|---|---|
| Game window, home screen, keyboard and mouse | [preview/Preview.cs](preview/Preview.cs), [preview/HomeScreenArt.cs](preview/HomeScreenArt.cs), [preview/Play.cs](preview/Play.cs) |
| Inventory, crafting, shortcuts, and mouse dragging | [preview/Building.cs](preview/Building.cs), [preview/Hotbar.cs](preview/Hotbar.cs), [preview/InventoryPointer.cs](preview/InventoryPointer.cs), [preview/SurvivalMenu.cs](preview/SurvivalMenu.cs) |
| Shared item, skill, and crafting rules | [protocol/SurvivalRules.cs](protocol/SurvivalRules.cs), [protocol/PresenceWire.cs](protocol/PresenceWire.cs), [server/SurvivalStore.cs](server/SurvivalStore.cs) |
| Spells, reagents, and travel | [preview/SpellCommands.cs](preview/SpellCommands.cs), [preview/Spellbook.cs](preview/Spellbook.cs), [server/TravelCasting.cs](server/TravelCasting.cs), [server/TeleportSpell.cs](server/TeleportSpell.cs), [server/TravelStore.cs](server/TravelStore.cs) |
| Combat, animation, and creatures | [server/PresenceRoster.cs](server/PresenceRoster.cs), [server/HuntStore.cs](server/HuntStore.cs), [preview/Sparring.cs](preview/Sparring.cs), [preview/HeldItems.cs](preview/HeldItems.cs), [preview/CharacterRig.cs](preview/CharacterRig.cs) |
| Terrain, towns, and building | [protocol/WorldTerrain.cs](protocol/WorldTerrain.cs), [protocol/TownLayout.cs](protocol/TownLayout.cs), [preview/Districts.cs](preview/Districts.cs), [server/ConstructionStore.cs](server/ConstructionStore.cs), [server/ExcavationStore.cs](server/ExcavationStore.cs) |
| World map and waypoints | [preview/WorldMap.cs](preview/WorldMap.cs), [protocol/TownGates.cs](protocol/TownGates.cs), [protocol/ChaosCavern.cs](protocol/ChaosCavern.cs) |
| Plot shops and skill perks | [server/VendorGoods.cs](server/VendorGoods.cs), [preview/MarketMenu.cs](preview/MarketMenu.cs), [protocol/SkillTiers.cs](protocol/SkillTiers.cs), [preview/SkillsMenu.cs](preview/SkillsMenu.cs) |
| Server startup and admin commands | [server/Program.cs](server/Program.cs), [server/Operator.cs](server/Operator.cs), [preview/HostMenu.cs](preview/HostMenu.cs), [preview/SoloPlay.cs](preview/SoloPlay.cs) |
| Character meshes, poses, and NPC labels | [preview/Characters](preview/Characters), [preview/CharacterAsset.cs](preview/CharacterAsset.cs), [preview/ImportedMotion.cs](preview/ImportedMotion.cs), [preview/TownNameplates.cs](preview/TownNameplates.cs) |

The clickable 3D game lives in `preview`. The small `client` project is a connectivity tool. Most gameplay files in `preview` extend the same `partial class Preview`, so methods in separate files can use the same game state.

## Trace an action before changing it

For a spell, start in `SpellCommands.cs`. The client translates the command or bound stick into a `CombatIntent` and sends it with the player pose. `server/PresenceRoster.cs` dispatches it to the relevant rules. The server checks and spends resources, then sends a status back. The client applies the relocation and shows the notice. Solo goes through this same path.

For a new collectible, decide what it does and where it comes from. Add the saved quantity and server rules first. Wire up the actions that award, consume, store, or drop it. Then add the item name, icon, and quantity display to the client. Test granting it, using it, and saving and reloading it. If a change adds network fields, update both readers and writers and bump the wire version so different builds cannot silently disagree. Append protocol enum values to preserve existing numeric values.

For a building change, identify the art file and the matching shared collision or support rule. Change both when a solid wall, stair, or floor moves. Walk through the result from both directions in solo and check the same area on a hosted server.

## Try a recipe change

1. Use a new Git branch and a fresh profile such as `recipe-workshop` for this exercise.
2. Find `"Wooden pickaxe"` in [protocol/SurvivalRules.cs](protocol/SurvivalRules.cs). In that recipe, change `Planks: 3` to `Planks: 4`. The crafting screen reads this shared table to display the price. The server uses the same table to check and consume the ingredients.
3. Build both projects and launch with `.\Start-Preview.cmd --profile recipe-workshop`. Open **Play Solo** and choose a name. Grant sticks and planks with `/give self stick 2` and `/give self planks 3`. Press **C**, search for **Wooden pickaxe**, and verify that it costs four planks and cannot be crafted yet.
4. Use `/give self planks 1` and craft the pickaxe. Open the pack with **I**, check that the ingredients were used, and drag the pickaxe to a hotbar slot. Leave and reopen the solo world to check that the pickaxe and its shortcut persist.

## Make a preview and checkpoint

The capture tool drives the real game and generates GIFs and PNGs. Python with Pillow is required for packaging the images. Launch-sensitive captures can use an isolated server build with `LOSTSHARD_SOLO_SERVER` set to its executable. Check the parameters in [tools/Capture.ps1](tools/Capture.ps1) for scenarios such as `-Inventory`, `-Solo`, `-Underworld`, and `-Species`.

```powershell
python -m pip install Pillow
$testBuild = Join-Path $env:TEMP 'LostshardWorkshopBuild'
dotnet build .\server\Lostshard.Server.csproj -c Release --artifacts-path $testBuild
$env:LOSTSHARD_SOLO_SERVER = Join-Path $testBuild 'bin\Lostshard.Server\release\Lostshard.Server.exe'
.\tools\Capture.ps1 -ArtifactsPath $testBuild -Inventory -Output 'Checkpoints\Workshop-Inventory.gif'
```

If you're learning Git, create a branch for your first experiment with `git switch -c workshop/my-first-change`. After both projects build and the feature works in play, use `git add` with the files you intended to edit and `git commit -m "Describe what changed"`. Keep copies of any irreplaceable save before changing save code. Saves are outside the repo in `%LOCALAPPDATA%\LostshardStandalone`. Profile identity files and private LAN invitations should stay on your machine or with the intended players.

For a build that stutters, turn on **Show FPS and frame time** in Settings. Compare the same route with **Shorter view distance** on and off. The HUD shows the average and P95 frame times. P95 is the frame time that 95% of the sampled frames meet or beat. Record the town, camera mode, and display settings when reporting a drop in frame rate. Placement meshes are grouped by chunk in `preview/Building.cs`. The excavation capture checks that a border edit rebuilds its neighbor and reuses the mesh farther away.

See [README.md](README.md) for the game controls, [DESIGN.md](DESIGN.md) for the design, and [NEXT-PLAYTEST.md](NEXT-PLAYTEST.md) for the current handoff.
