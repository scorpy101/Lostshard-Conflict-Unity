# Develop Lostshard: Conflict yourself

The game uses C# and the .NET 10 SDK on Windows. JSON holds the settings you’ll tune often. C# handles generation, interaction, and visuals.

| What to change | File |
|---|---|
| Seeds, village names, world boundary, road width, colors, and streaming ranges | [world.json](preview/Conflict/world.json) |
| Site placement, winding roads, and terrain height | [ConflictWorld.cs](preview/Conflict/ConflictWorld.cs) |
| Trees, houses, rock seams, portals, and landmarks | [ConflictScenery.cs](preview/Conflict/ConflictScenery.cs) |
| Controls, loading chunks, lighting, and interactions | [ConflictWalk.cs](preview/Conflict/ConflictWalk.cs) |
| The inherited combat, inventory, plot, and server systems | [Original code guide](CODE-GUIDE.md) |

## Your first edit

1. Open `preview/Conflict/world.json` in VS Code or Visual Studio. Change the village names, leaving at least one, or replace the first preview seed with any other integer.
2. Run `dotnet run --project .\preview\Lostshard.Preview.csproj -- --conflict`. The build copies the JSON beside the executable. Click the new seed button and follow the road toward the village.
3. In a published build you can edit its `Conflict/world.json` and relaunch to try a setting without compiling. Copy those changes back to the source JSON before your next build.
4. For a code edit, find the Village line in the `ConflictWorld` constructor and adjust its distance from the road. Rebuild and check both seeds. The world layout and rendering can be changed independently.

Run `dotnet build .\preview\Lostshard.Preview.csproj -c Release` and then run the executable in its Release output with `--capture-conflict <output-folder>` to exercise both fixed seeds. The automated check collects a mineral sample, crosses the portal, visits Chaos, and verifies that the number of live chunks stays bounded during travel. It also writes real game screenshots.

Use `dotnet publish .\preview\Lostshard.Preview.csproj -c Release -o .\Checkpoints\Conflict-Playtest` to export a runnable package. Keep that folder together. Moving it to another Windows computer requires the .NET 10 Desktop Runtime.

When we add persistent worlds, store their seed and generator version with the save. Keep placement and terrain rules independent of load order so seed and position are sufficient to reproduce a location.
