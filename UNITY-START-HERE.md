# Lostshard Conflict Unity

For all 23 C# files, see the [Unity script index](UNITY-SCRIPT-INDEX.md). For scene and gameplay wiring, follow the [step-by-step integration guide](UNITY-INTEGRATION.md#start-here).

The first Unity code package is in [Assets/Lostshard/Scripts](Unity/Assets/Lostshard/Scripts/README.md), organized by character, world, networking and editor responsibilities.

For the full walkthrough, including Blender shortcuts and voice prompts, open the [Unity and Blender build manual](UNITY-BUILD-MANUAL.md).

Follow the [Unity roadmap, checklist, and build guide](UNITY-ROADMAP.md) for the migration order and the first coding milestone.

This local fork preserves the standalone Conflict source at commit 5e010d6 and the six working-tree edits that followed it. The hunt waypoint edits are carried over as in-progress work. The original Conflict and Minecraft server repositories have their own folders and history.

## Open the project

1. In Unity Hub, choose **Add** and **Add project from disk**.
2. Select the **Unity** subfolder next to this guide. It contains **Assets**, **Packages**, and **ProjectSettings**.
3. Open it with the installed Unity 6 editor **6000.3.8f1**. Let Unity finish importing packages and assets.
4. Open **Assets/Scenes/SampleScene.unity**. In the Project window, find the four character OBJ meshes and their textures under **Assets/Lostshard/Characters**. Drag one into the scene to inspect it. If a model imports without its texture, create a URP/Lit material and assign its PNG to Base Map. Ghost translucency and Flame Skull fire need their own Unity materials or effects.

The project starts with Unity's Universal 3D template. The sample scene is a starting point for the port. The character OBJs contain geometry and texture coordinates. Rigged FBX files and animation clips can replace them later.

## What to reuse

| Source | Where it fits in Unity |
| --- | --- |
| [Conflict handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) and [reference images](docs/conflict-references) | Keep the gameplay and visual targets open while building your Unity scenes. The primary image shows the cottage, winding trail, ruins, distant Order skyline, and the four species. |
| [Original playable client](preview) | Use it to compare the controls, inventory, spellcasting, town layouts, and combat feedback. Rebuild its WPF rendering and UI with Unity scenes, prefabs, materials and UI Toolkit or uGUI. |
| [Authoritative server](server) and [shared protocol](protocol) | Keep the existing .NET 10 server as a separate process for initial parity. Port compatible packet types and a minimal client connection first. Keep inventory, combat, claims and spells authoritative on the server. |
| [Custom engine](engine) and [alternate client](client) | Reference implementations for terrain and rendering. Unity supplies the new renderer. |
| [Character source assets](preview/Characters) | Retains source, gameplay and town meshes. The Unity project already includes the lighter gameplay variants. |

The standalone projects target .NET 10. Keep their project folders beside the Unity project. Unity compiles the scripts under its own **Assets** folder, so bring over compatible C# code in small steps and compile after each step.

## A first scene you can build yourself

1. Save a new scene called **Willowbank**. Use Unity Terrain, prefabs, URP lighting, and a Volume to block out the cottage, path, trees, and the distant Order silhouette. The [primary visual reference](docs/conflict-references/world-and-species-target.png) is the composition target.
2. Add a capsule controller and a camera for first-person play. Add third-person views, then use Animator clips for walking and a full-arm attack. Try one character end to end before rigging the other three. Give gameplay-equivalent species the same collision dimensions.
3. Use prefabs for Order's gates, towers, ring, and services, and for Chaos's skull, lava, underground hall, and two exits. The original layouts are in the [town rules](protocol/TownLayout.cs) and the [handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md).
4. Connect the Unity client to a fresh local server save. Make one trip playable before scaling up. Leave Order, fight a Briarback, pick up its loot, collect the reward and buy a shelter bundle. Then bring in claims, inventory, magic and the rest of the world.
5. Keep editable art, lighting, and prefab changes in the Unity folder. Commit the scene, imported assets, and their .meta files together after a successful edit.

For a later server connection test, run the copied server from the repository root with an explicit fresh save. WorldDev does not automatically connect. The [gameplay integration guide](UNITY-INTEGRATION.md) explains how to configure the direct Unity connection, then wire gameplay and inventory.

```powershell
.\Start-Server.cmd --save ".\UnityPrototypeWorld.json" --generate-world --world-seed 317
```

The old Windows preview still uses its default per-user storage. For a side-by-side comparison from this copy, use a new preview profile and a separate server save. Keep the existing desktop shortcut for the original game as your baseline.
