# Gameplay Prototype 1

## Open and play

1. In Unity open **Assets/Lostshard/Scenes/Gameplay Prototype 1**. The menu **Lostshard → Gameplay Prototype → Create or Open Prototype 1** also opens it.
2. Start the local server in PowerShell from the Lostshard-Conflict-Unity folder:

   ```powershell
   dotnet run --configuration Release --project .\server\Lostshard.Server.csproj -- --world-seed 317 --save .\GameplayPrototype1-test.json
   ```

   The separate save keeps this test away from your normal world. The server listens on loopback port 26490. Stop any other server using that port first.
3. Press Play, enter a character name, and connect. WASD moves, Shift sprints, Space jumps, Ctrl crouches, and F5 cycles camera views.
4. I opens inventory. L opens the prototype workbench for crafting, utility spells, plot claims and clan founding. The server decides whether an action succeeds. F6 claims, F7 places and F8 removes a block in the existing building test. F11 and F12 invoke the existing tree test actions. Use these only where the server permits them.
5. Stop Play and stop the server with Ctrl+C. The test save persists.

The scene is based on NetworkDev and uses its existing server-backed systems. TownPreview 17 remains unchanged. The town artwork is still an editor preview and has not yet been connected to server collision or service locations. Seeded town placement and terrain alignment remain separate work.

## Import owned environment assets

Open **Window → Package Management → Package Manager**, choose **My Assets**, and sign in with the Unity account that owns the packages. Download and import each package you want to test. Review the import dialog before importing project settings or example scenes. Keep shader dependencies with their package.

Suggested order

- Low Poly Environment Nature Free (187052) for tree, rock and grass prefabs. Its listing reports URP support for Unity 2022.3.
- Stylized Tropical Island with Ruins (274389) for tropical vegetation, rocks and selected ruins in suitable regions. Check materials in this Unity 6 project before using them broadly.
- Stylized Grass Shader (143830) for an isolated URP grass test. Its listing reports URP compatibility for Unity 2021.3. Follow the package instructions for the required grass meshes and renderer setup.
- Fantasy Landscape (103573) for candidate trees, flowers and terrain art. Its listing reports Built-in compatibility and no URP compatibility for Unity 2022.3.11. Test or convert materials in a separate copy before adopting them.

Open **Assets/Lostshard/Environment/Lostshard Environment Profile** in the Inspector. Assign a URP ground material if suitable, then add tree prefabs to **Resource Tree Visuals**, grass or flower prefabs to **Ground Cover**, and small rock prefabs to **Rocks**. Start with one of each. Prefabs should have ground-level pivots and sensible metre scale. Ground cover and rocks are decorative and their colliders are disabled. Resource trees use the existing forest layout and resource state. The current world uses generated meshes with world-space UVs, so Unity Terrain-only shaders require adaptation.

Use **Cover Per Chunk** and **Rocks Per Chunk** to tune density. Start small and measure frame time. Scene and terrain generation remain usable with an empty profile.

## Character animation

In the prototype scene select Player and find **Prototype Avatar Motion**. Assign a rigged model prefab and an Animator Controller. Adjust model offset, rotation and scale to fit the controller. After importing matching idle, walk and optional run clips, open **Lostshard → Gameplay Prototype → Create locomotion controller** and assign the clips. Save the controller and drag it into **Animator Controller** on Prototype Avatar Motion. The optional controller can use float parameters Speed and VerticalSpeed and bool parameters Grounded and Moving. Root motion is disabled because Player Motor controls movement. Without a model, the existing stand-in gets a small cosmetic movement. The existing OBJ source files are static and require rigging and animation clips for articulated motion.

## Next milestones

- Import and visually validate one environment package and one rigged character.
- Match town collision, spawn points, vendors and banks to the server, then connect the TownPreview 17 layouts.
- Expand the workbench into a full spellbook, inventory and crafting UI, and add plot permissions, clan invitations and service interactions.
- Validate saved blocks and two-client behavior against the server before enabling seed-based town placement.
