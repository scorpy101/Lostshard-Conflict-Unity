# Integrating the Lostshard game in Unity

The Unity fork preserves the latest standalone code as the reference for gameplay. Unity runs the new player-facing client. The existing .NET 10 server still owns combat, spells, inventories, plots, clans, shops, skills and persistence. The local bridge calls the same protocol library as the original client so the Unity port can use these rules without creating a second implementation.

## What the preview folder contains

At the imported baseline, **preview has 146 C# files and 27 other tracked files**. The C# count consists of **18 files under preview/Conflict**, **32 capture files outside that subfolder**, and **96 other top-level client files**. The last group includes a test host and other helpers as well as gameplay presentation. A C# file is not necessarily a gameplay system.

| Source | What is physically there | Unity treatment |
| --- | --- | --- |
| [preview/Conflict](preview/Conflict) | Earlier landscape and art experiment with its own walk-through, map, shaders or materials, procedural scenery, and experimental building code. | Keep it as historical source in the fork. The Unity project does not compile or load it. |
| Capture files such as [HuntContractCapture.cs](preview/HuntContractCapture.cs) | Automated gameplay demonstrations and checks for survival, combat, shops, terrain, and travel. | Use the scenarios to define Unity acceptance checks. The Windows capture code stays with its original project. |
| [Preview.cs](preview/Preview.cs), [Play.cs](preview/Play.cs), [CharacterRig.cs](preview/CharacterRig.cs), and related files | Windows client entry point, WPF input, animation and model transforms, movement presentation, and control handling. | Unity player controller, prefabs, cameras and Animator. Keep the agreed controls and gameplay behavior. |
| [GameUi.xaml](preview/GameUi.xaml), [Hotbar.cs](preview/Hotbar.cs), [InventoryPointer.cs](preview/InventoryPointer.cs), [ClanMenu.cs](preview/ClanMenu.cs), [Spellbook.cs](preview/Spellbook.cs) | WPF UI, dragging input, rendering item slots, player menus, and spell controls. | Rebuild in Unity UI and bind each panel to server snapshots and actions. |
| [World.cs](preview/World.cs), [GroundBlend.cs](preview/GroundBlend.cs), town and creature art | Chunk visibility, WPF mesh/material building, visual flora, town props, NPCs, lighting, held tools, effects, and world navigation. | Use Unity chunk meshes and prefab systems. Use new Blender art for the hubs. Import useful mesh, image and font files with their licenses and metadata. |
| [NetworkPlay.cs](preview/NetworkPlay.cs), [RemotePlay.cs](preview/RemotePlay.cs), [SpellCommands.cs](preview/SpellCommands.cs) | Client requests, presentation of player updates, command names and hotbar behavior. | Route to the shared protocol through the Unity bridge. Reuse the spell aliases. Implement Unity snapshot presentation and input choices. |
| [server](server) and [protocol](protocol) | The active rules, data definitions, network formats, and simulation. | Run them directly through the existing server and the bridge's project reference. They retain their own target framework outside Unity Assets. |

## What you can call from Unity today

1. Publish the bridge by running **dotnet publish tools/UnityBridge/Lostshard.UnityBridge.csproj -c Release -o .launcher-build/unity-bridge** from this fork's root. The runtime component starts the resulting executable when its first request is sent.
2. Run the copied server on a fresh save, for example **.\Start-Server.cmd --save ".\UnityPrototypeWorld.json" --world-seed 317**. The default bridge route goes to the existing loopback server. An Inspector port override is available for an isolated local host.
3. Attach **LostshardGameplay** and assign the Unity player root. Unity adds **LostshardSessionBridge** as a required component. For a different project root, set **Executable Override** to the published bridge executable. The bridge requires .NET 10 or a self-contained publish.
4. Call **RegisterAsync** with a private saved character GUID and a valid name. Reuse that same GUID across sessions. Store it privately in your profile and keep it out of logs. Use **RefreshAsync** and **ActAsync** from your game loop or UI. Supply the player pose for the game action. The sample gameplay component uses the root position and yaw. Aim pitch, gear, species encoding and movement flags require your controller's actual state for complete gameplay.
5. Call **CastAsync("Moon Jump")** or another implemented alias to use the original spell costs and effects. The same method should be wired to the chat command and selected stick binding. Gameplay updates come back as JSON and a small typed health and mana view. Read the server notice before showing success.
6. Use **ClaimPlotAsync**, **PlaceBlockAsync**, **FoundClanAsync**, and **ReadClanAsync** for the first UI buttons. Map a targeted placement to the existing grid and material IDs. Keep a session active with regular presence updates while playing; the server expires inactive presence. Rendering a claim, showing clan members and saving local hotbar assignments are still Unity work.
7. Use **GetCapabilitiesAsync** to discover the server's available intents and build, clan and chest actions exposed by the bridge. The inventory, trade, skills, and combat UI can reuse the general **ActAsync** and the bridge routes. Some actions have extra requirements such as held equipment, proximity, clan roles, or reagent ownership. A valid action name alone does not satisfy these conditions.

This integration handles local Windows clients. The bridge is a separate process and currently connects to loopback. A Unity join flow with LAN invitations, a packaged solo host, equipped item and pose replication, and normal game HUD integration remain to be built. The original server continues to implement the rules it already supports. The [handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) still tracks gameplay features the original version lacks.

## Verified in this checkpoint

Unity 6.3 compiled the added component scripts. A separate loopback server on a fresh test save returned seed 317, accepted a character name, enforced Moon Jump's Magery requirement, formed a clan, created a plot, and answered clan and chest requests through the bridge. This verifies the transport and existing rules. Unity gameplay scene wiring remains open.

## Complete the integration in this order

1. **Player session and world state.** Make the character menu load the profile and call registration. Add a fixed-rate presence exchange, consume relocation and snapshot data, and present remote players and wildlife. Display construction deltas and plots from authoritative state.
2. **First outing.** Bind equip, attack, cast, loot, contract, inventory, vendor and placement to real Input System actions and UI. Test a fresh named character through earning supplies, placing a shelter and reopening.
3. **Town services and economy.** Map NPC and bank markers to interaction range, claims and doors. Wire chests, market and trading panels to snapshots, notices and transaction responses.
4. **Spellbook, skills and clans.** Generate legal choices from the rules and server state. Add spell binding, clan requests and chat, hill state, alignment feedback and guard reactions. Verify every completed system through a normal scene.
5. **World and release.** Integrate the finished Blender/Unity assets, match server collision and locations, and verify saves, two-person play and visuals against the full handoff. Package the matching server and bridge alongside the Unity build.
