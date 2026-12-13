# Using the Unity scripts

Everything that belongs under Unity's **Assets/Lostshard/Scripts** is in this folder. This fork already has the files in the right place. If you create a different Universal 3D project, copy the entire **Scripts** folder into **Assets/Lostshard** and retain its subfolders and .meta files. The project needs the **Input System** package and **URP**.

| Folder | Code |
| --- | --- |
| Character | Player movement, crouch clearance, jump, mouse look, and the three F5 views. |
| World | Original terrain height formulas ported from Conflict, chunk meshes and colliders, finite world bounds, and seed-driven placeholder prop positions. |
| Networking | The direct Lostshard server handshake and player snapshots. |
| Gameplay | Unity-facing methods for name registration, spells, and game actions. |
| Plots | World blocks, plots and excavation snapshots, claim and block requests. |
| Clans | Direct roster, chat and rally calls. |
| Inventory | Direct chest calls, backpack counts and hotbar drag and swap components. |
| Editor | Creates a self-contained editable World Dev scene with a player, materials, lighting, and town anchors. |

## First run

1. Open the URP project in Unity 6000.3.8f1 and let compilation finish. If prompted for the Input System backend, enable it. Confirm the Console has no compile errors.
2. Choose **Lostshard → Open World Dev**. This creates **Assets/Lostshard/Scenes/WorldDev.unity** if it is missing. On later uses it opens your saved scene.
3. Press Play. Click the Game view, move with WASD, look with the mouse, jump with Space and use Shift and Ctrl to sprint or crouch. F5 cycles first person, rear third person and front third person. Escape releases the mouse; click to return.
4. Select **World** in the Hierarchy to see seed, radius, build budget, ground material, and the optional wilderness prop prefab. Change those outside Play Mode and run again. The seed currently changes local decorative prop positions. The heightmap is the port of the original fixed terrain formulas.
5. Drag your town prefab under **Order Anchor** or **Chaos Surface Anchor** in the Hierarchy. Those anchors give you the original surface coordinates to design around. Use local colliders to test your current art. When switching to a server session, town geometry and collision need an agreed set of shared layout data.

The World Dev scene is an offline terrain and controls foundation. The Unity client can connect directly to the existing game server. WorldDev does not yet start and drive a full game session. The original .NET and WPF projects still live in the fork alongside Unity. Keep the server running as its own executable when wiring multiplayer or authentic solo gameplay. Spells, inventory, combat, and claims still need Unity input, UI and session integration.

[Full manual](../../../../UNITY-BUILD-MANUAL.md) · [Gameplay integration guide](../../../../UNITY-INTEGRATION.md)
