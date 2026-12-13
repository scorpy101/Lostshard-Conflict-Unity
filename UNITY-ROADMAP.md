# Lostshard - Conflict in Unity

For all 23 C# files, see the [Unity script index](UNITY-SCRIPT-INDEX.md). For scene and gameplay wiring, follow the [step-by-step integration guide](UNITY-INTEGRATION.md#start-here).

The first Unity code package is in [Assets/Lostshard/Scripts](Unity/Assets/Lostshard/Scripts/README.md), organized by character, world, networking and editor responsibilities.

For the full walkthrough, including Blender shortcuts and voice prompts, open the [Unity and Blender build manual](UNITY-BUILD-MANUAL.md).

Open the **Unity** subfolder of this fork in Unity Hub with **6000.3.8f1**. The Universal 3D template and four textured character stand-ins are in place. Unity batch import compiled and generated WorldDev. Full gameplay integration is pending.

Use the [Conflict handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) for game rules and the [primary scene](docs/conflict-references/world-and-species-target.png) and [town approaches](docs/conflict-references/order-chaos-routes-target.png) for visual targets. You will build new town geometry in Blender and assemble it in Unity. The saved Conflict source provides the world rules and gameplay baseline.

## Roadmap

| Phase | Codex coding work | Your Blender and Unity work | Proof |
| --- | --- | --- | --- |
| 1. Walkable terrain | Create one development scene with chunk loading and unloading, stable seed settings, mesh colliders, basic movement and a replaceable town anchor. | Make one gate or cottage shell. Use an existing character mesh to check scale. | Press Play, cross a chunk seam both ways without falling, revisit the same terrain, and swap the town prefab in the Inspector. |
| 2. Server connection | Build a small protocol adapter, join using a name, receive the world seed and spawn, and align the client surface and movement with the server. | Graybox Order's spawn, street and gate with walkable dimensions. | Join a fresh local save, walk out of Order, and reopen to the same world. |
| 3. First outing | Wire up inventory and hotbar, combat, creature loot, contract rewards, vendor purchases, plot claims, and persistent building. | Rig one character and make a Briarback stand-in, vendor and shelter pieces. | A new lawful player can hunt, loot, buy supplies and build a shelter that survives restart. |
| 4. Full gameplay | Integrate guards, alignment, death and loss, both banks and towns, spells and stick bindings, skills, player trade, plots and clan features. | Finish Order's walls, gates, dual spiral, walkable ring and services. Build Chaos's skull, lava, underground services, cake tree and two exits. Rig the other species. | Towns and services work in solo and hosted play. Run the lawful and murderer loops, recover drops and verify a clan event. |
| 5. Larger world and release | Expand seeded sites and roads, validate streaming and multiplayer with players far apart, and package the Windows build. | Finish the reference vista, day and night lighting, animated skull fire, translucency, and animations. | Test a clean playable build and compare gameplay screenshots with the reference. |

### What to use the remaining allowance on

With the reported **16% weekly and 100% five-hour remaining**, queue **Phase 1 only**. Prioritize the walkable chunk boundary and editable prefab anchor. A complete port spans multiple milestones and has no reliable credit estimate. Run one local task at medium effort and check Settings → Usage after the first verified result. If usage gets low, preserve the last working scene and log what passed. [OpenAI usage guidance](https://help.openai.com/en/articles/20001516-managing-usage-with-gpt-6-astra-in-work-and-codex)

## Implementation checklist

- [x] Separate local fork with the existing scripts, server, in-progress hunt changes and reference images.
- [x] Unity project files and four textured character stand-ins.
- [ ] Open the actual editor project and verify a clean import and compilation.
- [ ] Trace terrain and layout rules in [WorldTerrain.cs](protocol/WorldTerrain.cs), [WorldGeneration.cs](protocol/WorldGeneration.cs), and [World.cs](preview/World.cs). The existing seed changes features such as ruins and trails. The base terrain height uses fixed formulas today. Decide which features respond to the seed in the first slice and verify those using two seeds.
- [ ] Generate adjacent meshes from shared edge samples and provide a bounded chunk radius. Test mesh collision at the same edges.
- [ ] Save a development scene with a controllable player, Inspector seed and radius settings, and one replaceable town prefab anchor. Walk away and back to verify unloading and reproducibility.
- [ ] Connect Unity to the separate .NET server and test a fresh, named player and persistent world with the server's seed and generator version.
- [ ] Carry a hunt through actual input, combat, looting, inventory, gold, a material purchase and shelter placement. Reopen the world and verify the shelter.
- [ ] Add the two F5 views, full-arm attack animation, spells and binding, skills, law and guard responses, death drops, vendors, banking, storage, plots and clan events. Check the behavior against the handoff.
- [ ] Walk both Chaos exits and Order's spiral, test terrain streaming with two far-apart players, compare the playable vista with the reference, and record verified builds in the changelog and checklist.

## Step-by-step guide for your side

1. **Open the fork.** In Unity Hub, choose **Add → Add project from disk** and pick the **Unity** subfolder next to this guide. Open **Assets/Scenes/SampleScene.unity** after import. It is an art workspace you can use while the playable development scene is being built.
2. **Block out one structure in Blender.** Start with an Order gate or cottage shell. Keep its origin at ground level, use a consistent meter scale, and separate walkable geometry from decoration. Export a test FBX and compare its height and openings against the player capsule in Unity before adding detail. [Unity model import](https://docs.unity3d.com/6000.3/Documentation/Manual/ImportingModelFiles.html)
3. **Make a Unity prefab.** Import the FBX under **Assets/Lostshard/**. Add simple colliders for solid parts and leave the door opening clear. Make a prefab and assign it to the town anchor once Phase 1 lands. Walk through it before building more structures.
4. **Set town markers.** Use named child objects on each town prefab for spawn, exits, stairs and landings, bank and vendor points. For the first network test, line up the Order graybox with the existing server collision. Before the new town layouts go live, export their shared collision and service data to the server. Unity colliders by themselves only affect the local client.
5. **Rig and animate one species.** Bring a rigged FBX and clips into Unity. Try a Generic rig for a custom skeleton. Start with idle, walk, run, and attack. Keep motion in the controller during the first pass and inspect the attack from the side in third-person view. Apply the same playable collision dimensions across all four species.
6. **Light one small scene.** Use the cottage and trail to check material scale, shadows and view depth from a moving camera. Then add the restrained translucent flame and the Ghost effect. Compare a gameplay screenshot with the actual reference before expanding the scene.
7. **Save and test as you go.** Commit scenes, prefabs, source assets and matching .meta files together. Test the walkable paths after each significant geometry change. Use a fresh named server save for integration testing.

## Coding boundary

Keep the current .NET server running as a separate process during the migration. It owns inventory, combat, alignment, spells, economy and persistence. Unity handles presentation, input and terrain meshes, with a small client adapter for the shared rules it needs. Once connected, use the server world seed and version. Keep art editable in Unity and share coordinates and collision with the server wherever they affect play. [Unity .NET profile support](https://docs.unity3d.com/6000.3/Documentation/Manual/dotnet-profile-support.html)
