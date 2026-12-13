# Lostshard Unity code and migration map

Look inside **Unity/Assets/Lostshard/Scripts** for the code the Unity editor compiles. The Unity client connects straight to the Lostshard game server. It opens and decodes the original wire messages in Unity C#, without a bridge executable or an old preview client running in the background.

The original **server/** remains the authoritative host for this checkpoint. If you want solo rules and a dedicated host built entirely from Unity-compatible source as well, that is the next simulation port. Keep the authority rules reusable inside Unity and run the same simulation in-process for solo or in a Unity Dedicated Server build for multiplayer. Match recorded behavior before replacing the current server.

## Code organized by responsibility

| Folder | Implemented today | Next work in this folder |
| --- | --- | --- |
| Character | Controller, jump, sprint, crouch and F5 cameras. | Species selection, rig sockets, Animator state, hand and weapon presentation, pose flags and shared collision. |
| Gameplay | Direct server facade, profile registration, ordered presence polling, relocation and original spell aliases. | Login and reconnection screens, spawn selection, spellbook UI state, stick bindings, hit and spell feedback, skills and alignment. |
| Networking | Direct handshake, presence and player snapshots. | Persistent presence channel for frequent traffic, creature/loot presentation data, LAN invitation security and reconnect behavior. |
| Plots | Direct plot read, claim, placement and removal through the server, plus block, excavation and land ownership snapshot models. | Render saved blocks and claim outlines, implement preview placement and permissions UI, and prove an actual shelter survives restart. |
| Inventory | Direct chest reads and transactions, basic authoritative material counts, and backpack-to-hotbar assignment and slot swaps. | Build the inventory panel prefab, add a drag ghost, present all item and equipment counts, craft, drop, and connect hotbar use to gameplay. |
| Clans | Direct clan state, chat and rally calls, plus founding through the gameplay component. | Panel, invite and acceptance flows, headquarters, hill progress and event feedback. |
| World | Base terrain formulas, finite chunk loading, collisions, seeds for local scenery and town anchors. | Author new hub prefabs, matching collision, roads, seeded sites, water, NPC services and travel. |
| Editor | WorldDev scene setup and direct connection smoke check. | Extend verification when rebuilding the complete play loop. |

Keep runtime logic in these groups. Add new groups such as **Combat**, **Magic**, **Towns**, or **Interface** when they develop their own components. Fifty or more C# files is plausible for the complete game. Aim for a clear responsibility per file and a verified feature per milestone.

## Connect a Unity scene

1. Start the current server from the fork root with **.\Start-Server.cmd --save ".\UnityPrototypeWorld.json" --world-seed 317**. An existing standalone save is unnecessary for this test.
2. Open WorldDev or your authored scene. Add **LostshardGameplay** to a scene object. Set **Player** to the player root in the Inspector and set host and port to **127.0.0.1** and **26490** for the default server.
3. Add **GameplaySession** to the same object and assign the **Player Motor** component. In a login controller, save one private GUID for the profile. Move the player to your spawn marker and call **ConnectAsync(profileId, name)**. Confirm **NameRegistered** before enabling play. Keep the GUID private. The session polls presence and feeds camera pitch, movement flags, held item and look direction into the pose. Call **SetHeldItem** when equipment changes.
4. Subscribe to **PresenceReceived** and **PlotStateReceived**. The first reports combat status, common inventory counts, clan state and nearby players. The second reports revisions, world seed, claims, blocks, and excavations. The session applies server relocation to the player. Connect its state to your respawn screen and world presenters before enabling networked combat and travel.
5. Switch one instrumented control at a time to **CastAsync**, **ClaimPlotAsync**, **PlaceBlockAsync**, **FoundClanAsync**, **ReadClanAsync**, or **ChestAsync**. Use the received notice to decide whether a request worked. WorldDev remains offline until a menu calls **ConnectAsync**. The Unity component itself never launches a helper process.
6. For drag and drop, add **InventoryHotbar** to your Canvas or inventory root and assign its **Gameplay** field. Add an EventSystem with an Input System UI Input Module and a Graphic Raycaster on the Canvas. Give a slot an Image or another raycast target, CanvasGroup, and **InventorySlotView**. Set **Hotbar Index** to -1 for a backpack resource or 0–8 for an assignment. Pick the item for a backpack slot and drag it to the hotbar. Drag another hotbar slot onto it to swap. These operations leave authoritative quantities on the server.
7. For the first integration test, run a fresh profile through the name check, try Moon Jump without Magery, claim buildable ground, found a clan, and read its roster. Use the output to debug each controller independently of animation or materials.

## Move the remaining simulation into Unity

1. Extract save models, inventory transactions, combat, skill and spell effects, plot permissions, clans and NPC services into pure C# assemblies under **Scripts/Simulation**. Give each domain a subfolder. Preserve numeric IDs, time units, cooldowns, and notice codes.
2. Isolate .NET-only concerns at assembly edges. Replace host-specific socket, path, clock, and persistence APIs with Unity-compatible host implementations. Keep gameplay state independent of scenes, GameObjects, and the Unity main thread.
3. Add a Unity solo host that instantiates the simulation directly. Add a headless Unity dedicated server target for multiplayer, against the same simulation and save schemas. Keep server authority for inventory, damage, spells and claims in online play.
4. Replay parity scenarios from the [gameplay handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) before cutting over. Prioritize named join, harvest, craft, hunt, loot, plot, shelter, spell costs, alignment and clan persistence. Compare denial paths and saved reopen state as well as successful actions.

For the old Windows client inventory and presentation source, see [preview](preview). The [build manual](UNITY-BUILD-MANUAL.md) covers Blender, rigs, prefabs, towns and the full scene workflow.
