# Develop Lostshard: Conflict yourself

The game uses C# and the .NET 10 SDK on Windows. JSON holds the settings you’ll tune often. C# handles generation, interaction, and visuals.

Update [CHECKLIST.md](CHECKLIST.md) and add player-facing notes under **Unreleased** in [CHANGELOG.md](CHANGELOG.md) before publishing. Use `+` for additions, `~` for changes and fixes, and `-` for removals. Reference the checklist ID when a build advances an item. Check an item after its stated verification passes. The publish script checks the IDs, files notes under the build, and includes both files beside the executable.

## Order's Briarback contract

In the normal game, visit Chuck at Order's market and press E. Accept the Briarback contract and select **Mark hunting grounds** for a waypoint to the western meadow. Defeat a Briarback and recover the drop. Chuck pays 6 carried gold when you return and turn it in. You can repeat the hunt.

Chuck and Marvin's shop in Chaos sell 12 building planks for 4 carried gold. The planks go to the normal inventory and can be assigned to any hotbar slot. The pack must have room for the whole bundle. These are starter prices for playtesting. Use a matching Conflict client and server for this build.

## Seeded wilderness in the playable client

Select **Solo Worlds** and **Create world** to start with a new seed. The host saves the seed and generator version, then sends them to the client. Open the world map to find remote ruin waypoints and the trails from the routes near Order and Chaos. The ruins, trails, and regional wildlife positions vary by seed. Ruin walls are solid, and the ruins are protected from claims and excavation. Existing saves without a seed keep the original layout.

For a reproducible hosted world, start the server with `--save <new-world.json> --world-seed 317`. A saved seed takes precedence on reopen. `--capture-wilderness <output-folder>` compares two hosted worlds and verifies saved layout, local rendering, wall support, creatures, and claim protection. [WorldGeneration.cs](protocol/WorldGeneration.cs) owns this generation step. The playable terrain and both authored cities retain their fixed layout while seed-specific ruins are integrated.

| What to change | File |
|---|---|
| Seeds, village names, world boundary, road width, colors, and streaming ranges | [world.json](preview/Conflict/world.json) |
| Site placement, winding roads, and terrain height | [ConflictWorld.cs](preview/Conflict/ConflictWorld.cs) |
| Trees, houses, rock seams, portals, and landmarks | [ConflictScenery.cs](preview/Conflict/ConflictScenery.cs) |
| Curved roofs, tile courses, windows, and planters | [ConflictWayhouse.cs](preview/Conflict/ConflictWayhouse.cs) |
| Creek water, bridge boards, and the watermill | [ConflictWaterside.cs](preview/Conflict/ConflictWaterside.cs) |
| Clouds, sunlight color, and distant ridge silhouettes | [ConflictSky.cs](preview/Conflict/ConflictSky.cs) |
| Animated portal, embers, and Ghost material | [ConflictPortalArt.cs](preview/Conflict/ConflictPortalArt.cs), [ConflictSpeciesEffects.cs](preview/Conflict/ConflictSpeciesEffects.cs) |
| Homestead grid, supported pieces, and local save rules | [ConflictPlot.cs](preview/Conflict/ConflictPlot.cs) |
| Place or remove pieces, look at the grid, and change levels | [ConflictBuildControls.cs](preview/Conflict/ConflictBuildControls.cs) |
| Homestead wall, window, arch, roof, and lamp meshes | [ConflictPlotArt.cs](preview/Conflict/ConflictPlotArt.cs) |
| Order gate, Chaos cave facade, and roadside travelers | [ConflictOrderGate.cs](preview/Conflict/ConflictOrderGate.cs), [ConflictChaosArt.cs](preview/Conflict/ConflictChaosArt.cs), [ConflictTownLife.cs](preview/Conflict/ConflictTownLife.cs) |
| Grain on stone and timber, fireflies, and contact shadows | [ConflictMaterials.cs](preview/Conflict/ConflictMaterials.cs), [ConflictAir.cs](preview/Conflict/ConflictAir.cs) |
| Controls, loading chunks, lighting, and interactions | [ConflictWalk.cs](preview/Conflict/ConflictWalk.cs) |
| Repeatable Order hunts, Cragwolf combat and loot, gold, sword upgrades, saved player-death piles, and construction-supply purchases | [ConflictExpedition.cs](preview/Conflict/ConflictExpedition.cs), [RuinExpedition.cs](protocol/RuinExpedition.cs) |
| The inherited combat, inventory, plot, and server systems | [Original code guide](CODE-GUIDE.md) |

## Your first edit

1. Open `preview/Conflict/world.json` in VS Code or Visual Studio. Change the village names, leaving at least one, or replace the first preview seed with any other integer.
2. Run `dotnet run --project .\preview\Lostshard.Preview.csproj -- --conflict`. The build copies the JSON beside the executable. In Order, interact near the center to accept a Cragwolf hunt, then follow the road past the village to Wayside Ruin.
3. In a published build you can edit its `Conflict/world.json` and relaunch to try a setting without compiling. For a visual edit, change one color in `style.wayhouseRoof` or `style.meadowLight`. Use six-digit hex colors such as `#A36854` and leave the number of colors in each list intact. Copy those changes back to the source JSON before your next build.
4. For a code edit, find the Village line in the `ConflictWorld` constructor and adjust its distance from the road. Rebuild and check both seeds. The world layout and rendering can be changed independently.

Run `dotnet build .\preview\Lostshard.Preview.csproj -c Release` and then run the executable in its Release output with `--capture-conflict <output-folder>` to exercise both fixed seeds. The automated check verifies the Order contract offer, bridge surface, portal travel to Chaos, chunk streaming, four-hit vein mining, repeatable ruin hunts, Cragwolf bounty, saved player-drop recovery (gold and building supplies), and sword purchase/recovery. In play, `E` strikes the roadside vein until it yields four building pieces. `V` buys twelve pieces for four gold in Order or Chaos. At the homestead, `B` opens build mode; each placed piece consumes one supply and removing it returns one. Captures also include the four species effects. The normal no-argument desktop launch opens the full game menu with its existing inventory, spells, survival, and multiplayer features. `--conflict` explicitly opens the narrower world and hunt prototype; it is not a replacement for the full client. The art and integration still need substantial work toward the supplied reference and intended Conflict loop.

Use `dotnet publish .\preview\Lostshard.Preview.csproj -c Release -o .\Checkpoints\Conflict-Playtest` to export a runnable package. Keep that folder together. Moving it to another Windows computer requires the .NET 10 Desktop Runtime.

Run `./tools/Publish-Conflict.ps1 -DesktopShortcut` to save a timestamped package in your Desktop's Lostshard-Conflict folder and point the separate Conflict icon at it. Homesteads are saved by seed under `%LOCALAPPDATA%/LostshardConflict/homesteads-v1`. Use a new seed while testing changes to site placement or module size.

When we add persistent worlds, store their seed and generator version with the save. Keep placement and terrain rules independent of load order so seed and position are sufficient to reproduce a location.
