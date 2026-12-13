# Lostshard Unity script index

This is the C# inventory for branch **codex/conflict-unity**, checked against the Unity project at code checkpoint **b2d1581**. The table covers **Unity/Assets/Lostshard/Scripts**. The count includes runtime code and editor tools. Unity metadata, template tutorial scripts, packages, the standalone server and the old Windows client are outside this tally.

| Folder | C# files | Purpose |
| --- | ---: | --- |
| Character | 2 | Local movement and camera |
| Clans | 2 | Clan requests and wire values |
| Editor | 2 | Scene setup and verification |
| Gameplay | 3 | Sessions, gameplay actions and spells |
| Inventory | 4 | Chest calls, inventory counts and hotbar UI |
| Networking | 4 | Shared network transport and presence data |
| Plots | 2 | Construction and plot data and requests |
| World | 4 | Chunk streaming and terrain |
| **Total** | **23** | **21 runtime files and 2 editor-only files** |

## Character · 2

- [PlayerCameraRig.cs](Unity/Assets/Lostshard/Scripts/Character/PlayerCameraRig.cs) — Mouse look, cursor capture, first-person and two F5 views, and camera clearance around obstacles. Supplies aim pitch to the session.
- [PlayerMotor.cs](Unity/Assets/Lostshard/Scripts/Character/PlayerMotor.cs) — Movement, crouch clearance, sprint, jump, world bounds, and player pose. Applies authoritative relocations and the Moon Jump movement effect.

## Clans · 2

- [ClanClient.cs](Unity/Assets/Lostshard/Scripts/Clans/ClanClient.cs) — Sends clan and public chat actions, reads clan messages and online clanmates, and exchanges rally requests.
- [ClansActions.cs](Unity/Assets/Lostshard/Scripts/Clans/ClansActions.cs) — The clan action and result codes shared with the current server.

## Editor · 2

- [DirectConnectionCheck.cs](Unity/Assets/Lostshard/Scripts/Editor/DirectConnectionCheck.cs) — Editor batch check against a fresh local server. Checks seed, name registration, spell rules, clan state, plot claim, and chest response.
- [WorldDevSetup.cs](Unity/Assets/Lostshard/Scripts/Editor/WorldDevSetup.cs) — Implements **Lostshard → Open World Dev**, creates the starter scene if needed, and checks terrain mesh seams and seeded prop placement.

## Gameplay · 3

- [GameplaySession.cs](Unity/Assets/Lostshard/Scripts/Gameplay/GameplaySession.cs) — Connects a named profile, supplies the motor's current pose, polls presence, and applies state to the local player. Login and failure UI attach here.
- [LostshardGameplay.cs](Unity/Assets/Lostshard/Scripts/Gameplay/LostshardGameplay.cs) — Public Unity component for sending gameplay actions, casting spells, reading and editing plots, clan requests, and chest operations. Publishes presence and plot updates.
- [SpellNames.cs](Unity/Assets/Lostshard/Scripts/Gameplay/SpellNames.cs) — Maps familiar commands and incantations to the existing server spell actions. Use it indirectly through **CastAsync**.

## Inventory · 4

- [ChestClient.cs](Unity/Assets/Lostshard/Scripts/Inventory/ChestClient.cs) — Direct chest protocol, including contents, carried counts, lock state, and store/take responses.
- [InventoryActions.cs](Unity/Assets/Lostshard/Scripts/Inventory/InventoryActions.cs) — Chest actions, item IDs, and server result codes.
- [InventoryHotbar.cs](Unity/Assets/Lostshard/Scripts/Inventory/InventoryHotbar.cs) — Reads supported carried material counts from presence updates and manages the nine hotbar assignments.
- [InventorySlotView.cs](Unity/Assets/Lostshard/Scripts/Inventory/InventorySlotView.cs) — uGUI slot label and drag/drop handling for backpack-to-hotbar assignment and swapping hotbar positions.

## Networking · 4

- [EditorAccess.cs](Unity/Assets/Lostshard/Scripts/Networking/EditorAccess.cs) — Lets the editor-only verification code access internal networking classes. It has no scene component or runtime service.
- [LostshardWire.cs](Unity/Assets/Lostshard/Scripts/Networking/LostshardWire.cs) — Direct TCP handshake, timeouts, packet reads and writes, and binary field helpers.
- [NetworkingActions.cs](Unity/Assets/Lostshard/Scripts/Networking/NetworkingActions.cs) — Combat intents and notices, equipment display IDs, alignment and respawn values.
- [PresenceClient.cs](Unity/Assets/Lostshard/Scripts/Networking/PresenceClient.cs) — Sends player pose and actions, and decodes health, mana, alignment, inventory, relocation, clan and nearby-player fields.

## Plots · 2

- [PlotClient.cs](Unity/Assets/Lostshard/Scripts/Plots/PlotClient.cs) — Reads and sends construction requests. Defines typed blocks, plot ownership and trust, excavation cells and revision snapshots.
- [PlotsActions.cs](Unity/Assets/Lostshard/Scripts/Plots/PlotsActions.cs) — Construction action and result codes for operations such as read, claim, place, remove, trust and release.

## World · 4

- [ChaosHighlands.cs](Unity/Assets/Lostshard/Scripts/World/ChaosHighlands.cs) — Height and ash formulas around Chaos.
- [ChunkWorld.cs](Unity/Assets/Lostshard/Scripts/World/ChunkWorld.cs) — Loads and unloads terrain chunks, generates matching meshes and colliders, and places deterministic decorative props.
- [TownTerrain.cs](Unity/Assets/Lostshard/Scripts/World/TownTerrain.cs) — Grading formulas for Order, its outer wards, and the Chaos skull approach.
- [WorldTerrain.cs](Unity/Assets/Lostshard/Scripts/World/WorldTerrain.cs) — Shared terrain-height coordinates, river and bridge geometry, and world bounds.

## Which scripts do I attach?

- **Already wired into WorldDev:** **PlayerMotor** on the player, **PlayerCameraRig** on the camera, and **ChunkWorld** on the world root.
- **Attach while building the online scene:** **LostshardGameplay** and **GameplaySession** on a GameSession object. Assign their player references. Add **InventoryHotbar** to the inventory root and **InventorySlotView** to each UI slot.
- **Called from code:** The network and domain clients, protocol enums, spell aliases, and terrain helpers. These classes do not appear as components in **Add Component**.
- **Used in the editor:** **WorldDevSetup** through the Lostshard menu and **DirectConnectionCheck** through Unity batch mode.

Start with the [build manual](UNITY-BUILD-MANUAL.md#1-create-or-open-the-project) for your first editor or art session. Follow the [integration guide](UNITY-INTEGRATION.md#start-here) when you want the new scene to send real game actions or show server data. Use the [roadmap](UNITY-ROADMAP.md) to track finished milestones.
