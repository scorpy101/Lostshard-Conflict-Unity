# Lostshard - Conflict

The first Unity code package is in [Assets/Lostshard/Scripts](Unity/Assets/Lostshard/Scripts/README.md), organized by character, world, networking and editor responsibilities.
## Unity and Blender build manual

This manual takes you from an empty Unity project to a standalone Windows release. You already have the first project files in this fork. The existing C# server and game are your behavior reference. You are building new art, towns, and a Unity client around those rules.

Use the [roadmap and checklist](UNITY-ROADMAP.md) to track milestones. Keep the [gameplay handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md), [main art reference](docs/conflict-references/world-and-species-target.png), and [Order and Chaos reference](docs/conflict-references/order-chaos-routes-target.png) open while you work. Treat measurements and animation timings in this guide as starting values for testing. For gameplay dimensions and timings already implemented on the server, use the shared source as the baseline.

This guide describes the finished direction. In the current checkout, the Unity template, four textured character stand-ins, and the standalone source are present. The offline WorldDev scene compiles and opens in Unity batch mode. Terrain seams and seed-based prop samples passed the starter check. Hands-on play and the full gameplay port remain open.

## Which document to open

Use this manual when you're working in Blender, creating a Unity scene or prefab, rigging, animating, or checking the build. Open the [script index](UNITY-SCRIPT-INDEX.md) when you need the exact component or file name. Switch to the [integration guide](UNITY-INTEGRATION.md#start-here) when a scene needs real profile, world, combat, inventory, spell, plot, or clan state. Follow its **Continue when** checks before adding the next feature. Use the [roadmap](UNITY-ROADMAP.md) to record milestones.

## Contents

| Chapters | Start here |
| --- | --- |
| 1–2 | [Project and movement](#1-create-or-open-the-project) |
| 3–4 | [First Blender building and Unity prefab](#3-make-your-first-building-in-blender) |
| 5–6 | [Order and Chaos](#5-build-order-as-a-full-town) |
| 7–9 | [Character rigs, animation clips and Animator](#7-prepare-and-rig-the-four-characters) |
| 10–11 | [Finite seeded world and server integration](#10-set-up-the-finite-world-seed-and-streaming) |
| 12 | [Blender keys and practice animation](#12-blender-keyboard-refresher-and-a-hands-on-rig-exercise) |
| 13 | [Testing and Windows release](#13-test-build-and-hand-over-the-game) |
| 14 | [Copyable prompts for help](#14-copyable-prompts-for-asking-for-help) |

## 1. Create or open the project

1. **Use the existing copy.** Open Unity Hub, choose **Add → Add project from disk**, and select the **Unity** subfolder beside this file. Open it with **6000.3.8f1**. If creating a fresh copy, choose **New project → Universal 3D**, name it **Lostshard Conflict Unity**, and use a separate folder. Keep the standalone source available in the parent repo.
2. **Check the editor install.** In Hub, look under **Installs** for that version. Use **Add modules** if the Windows build target you intend to ship needs a module. Keep a teammate or second computer on the same editor version until you deliberately upgrade.
3. **Wait for the first import.** Open **Window → General → Console** and resolve red errors before moving on. If a package fails, open **Window → Package Management → Package Manager** and inspect its error. The project already declares URP and Input System in **Unity/Packages/manifest.json**.
4. **Check the rendering and input settings.** In **Edit → Project Settings → Graphics**, confirm a URP pipeline asset is assigned. Check **Quality** too for overrides. Under **Player → Other Settings**, choose the new Input System for this Unity client and let the editor restart if prompted. Keep this editor's package versions under Git.
5. **Make your folders.** Under **Assets/Lostshard**, make **Scenes**, **Scripts**, **Prefabs**, **Materials**, **Animations**, **Settings**, and **Tests**. Keep the existing **Characters** folder. Save Blender originals outside **Unity/Assets**, for example in **ArtSource**, and export interchange files into the folder Unity imports. Keep exported textures beside their assets or in a named texture folder.
6. **Save three scenes.** Make **Bootstrap** for menus and game startup, **WorldDev** for the first playable terrain slice, and **ArtLab** for lighting, rigs, and materials. Add **Bootstrap** and the game scene to your build's scene list when they are ready. For now, open **WorldDev** directly to test.
7. **Commit the baseline.** Track **Assets**, **Packages**, **ProjectSettings**, and asset **.meta** files. Keep **Library**, **Temp**, build outputs, profile data, and disposable world saves local. The fork's Git ignores cover the generated Unity folders. Save a commit after you can close and reopen the project.

## 2. Get moving in a small scene

1. **Make a scale test room.** In **WorldDev**, add a plane named **TestGround**, a directional light, and cubes for a step, doorway, and a low ceiling. Use the existing player capsule and stance dimensions from the standalone source when integrating the server. Until then, a 1.5 m capsule is a useful provisional yardstick.
2. **Build the player prefab.** Create an empty **PlayerRoot** at ground level. Add a **CharacterController** to it. Set its center halfway up the capsule, then adjust its radius, step offset, and slope limit against the test room. Put the character mesh under a child named **Visual** and the camera under **ViewPivot**. Keep the root at scale 1. Never use species mesh scale to determine the collider.
3. **Create an Input Actions asset.** In the Project window use **Create → Input Actions** and name it **LostshardControls**. Add a **Gameplay** map and a separate **UI** map. Attach a **PlayerInput** component to the player or read the actions from one input adapter script. Use one approach consistently.
4. **Bind the gameplay actions.** Create **Move** as a Vector2 2D composite on WASD and **Look** as Vector2 on mouse delta. Add **Jump** on Space, **Sprint** on Left Shift, **Crouch** on Left Ctrl, **Primary** on left mouse, **Secondary** on right mouse, **Interact** on E, **Inventory** on I, **CameraMode** on F5, **Coordinates** on F3, **Chat** on Enter, **Command** on slash, **Pause** on Escape, and **Hotbar** slots on number keys. Put each binding in one place and expose rebinding later.
5. **Wire movement first.** Create a script named **PlayerMotor.cs** with a matching **PlayerMotor** class. Add Inspector references to the CharacterController, ViewPivot, and the input adapter. Rotate the root from horizontal mouse input and clamp vertical pitch on the pivot. Move relative to the player's horizontal axes. Integrate gravity and jump velocity, then apply the displacement through the controller. Keep the player controller in charge of movement. Do not let an animation move the authoritative position.
6. **Wire cameras next.** Keep one active camera and switch the rig among first person, rear third person, and front third person. Use a sphere cast to pull a third-person camera in before it clips walls. Keep first-person view hands on a separate visual layer and hide the local head there. Restore the full world model in both F5 views.
7. **Check input focus.** When inventory, settings, or chat opens, disable look and attack actions and unlock the cursor. Restore gameplay input on close. Keep server polling active behind menus in hosted play. Test that clicking UI never swings or breaks a block.
8. **Test and prefab.** Drag **PlayerRoot** from the Hierarchy into **Prefabs**. In Play Mode verify forward and backward separately, both mouse axes, jump and crouch under a ceiling, and all three camera modes. Change prefab values rather than overriding every placed instance.

A practical script split is **PlayerInputAdapter** for bindings, **PlayerMotor** for movement, **PlayerCameraRig** for camera and cursor, and **CharacterPresentation** for Animator and equipment sockets. Click a compiler error to open its source. Resolve the first error before chasing downstream errors. To configure a script, attach it to the owning GameObject and drag the listed scene or prefab references into its Inspector fields.

[Unity Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html)

## 3. Make your first building in Blender

Use a simple Order gate module first. It will teach you measurements, mesh editing, surface detail, origins, export, and collision before you commit to a town.

1. Open Blender and choose **File → New → General**. Save immediately as **ArtSource/Order/Order_Gate.blend**. Keep the camera and light out of the asset collection or delete them from this new file.
2. In **Scene Properties → Units**, select **Metric** and leave Unit Scale at **1.0**. Open the sidebar with N. Under **Item**, use the Dimensions fields for exact sizes.
3. Make collections named **Export**, **Measurements**, and **References**. In the Outliner, use right-click **New Collection**, then move selected objects with M. Put the finished meshes in Export.
4. Add a plane at world Z=0. Name it **FloorGuide** and put it in Measurements. Add a stand-in cube the height and width of the Unity player capsule to check clearance from the viewport.
5. Add a cube with **Shift+A → Mesh → Cube**. In Object Mode set dimensions to approximately **1 × 1.4 × 4.2 m**. Enter the Z location as half the height so its base rests at Z=0. Name it **Pier_Left**.
6. Move the pier left along X. Duplicate with **Shift+D**, then X, to make **Pier_Right**. Leave enough space for the full doorway. Use a wider opening for a main town gate than for a house door.
7. Select each pier and use **Object → Apply → Scale**. This keeps bevel widths meaningful. In **Modifiers → Add Modifier**, add **Bevel**, try a width around **0.04 m** and two segments, and inspect corners. Use **Shade Auto Smooth** or **Shade Smooth by Angle**, depending on the Blender version.
8. Add a lintel above the opening with another cube. For an arched version, use the simple lintel as the first export, then build a decorative curved arch separately. Verify that the arch keeps enough headroom at the sides where the player capsule can walk.
9. To make a curved test arch, add a circle in Edit Mode, rotate it upright and delete the lower vertices in Edit Mode to keep the top half. Set the 3D cursor at the arch center and choose **3D Cursor** as pivot. Duplicate the arc with **Shift+D**, then right-click to leave it in place. Scale it inward with **S**, and select both arcs, which should have the same vertex count. Use **F3 → Bridge Edge Loops**. Add a **Solidify** modifier for depth. Put the arc in front of the lintel while you test, then use the visible arch shape for the final gate opening.
10. Make one standing wall module around 4 m wide. Add a stone cap and a corner treatment. Use **Alt+D** for linked duplicates of repetitive decoration so you can edit the source mesh and update all instances in Blender.
11. Make distinct material slots for Order limestone, timber, roof tile, iron, and dull gold. Assign slots to selected faces in Edit Mode. Use the same names across modules. Save nearby textures as image files and wire simple Blender material previews. Build the final URP materials in Unity using those textures.
12. For custom UVs, mark seams on edges where breaks will be hidden, select the mesh in Edit Mode, and use **U → Unwrap**. For straightforward stone or timber modules, use a projection as a first pass. Inspect with a checker texture and correct obvious stretch. Use comparable texture scale on adjacent modules.
13. Place the asset pivot at ground level on the centerline of the gate. Position the 3D cursor there, then use **Object → Set Origin → Origin to 3D Cursor** on the appropriate root object. Put individual pivots at hinges for moving doors.
14. Add an empty named **Order_Gate_Root** at that origin. Parent finished mesh objects to it with **Ctrl+P → Object (Keep Transform)**. Leave the guides in their own collection. Save the .blend file before export.
15. Select only the root and its export meshes. Choose **File → Export → FBX**. Enable **Selected Objects**, include Mesh and Empty, and disable animation for architecture. Start with Forward **-Z** and Up **Y**, then verify orientation in Unity with this one test asset before exporting the whole kit.
16. Export to **Unity/Assets/Lostshard/Environment/Order/Order_Gate.fbx**. Let Unity import it. Select it in Project, check its Model preview, and compare against a 1 m cube. Fix unit or axis discrepancies at the source or in a common export preset before doing further work.

[Blender FBX export](https://docs.blender.org/manual/en/4.4/addons/import_export/scene_fbx.html) · [Unity model import](https://docs.unity3d.com/6000.3/Documentation/Manual/ImportingModelFiles.html)

## 4. Turn the model into a Unity prefab and mark a town

1. Open **ArtLab** or **WorldDev**. Drag **Order_Gate.fbx** from Project into the Hierarchy and reset the placed root transform.
2. For each material, use **Create → Material**, choose **Universal Render Pipeline/Lit**, assign Base Map and optional Normal Map textures, and adjust metallic and smoothness. Let stone stay matte. Check that a normal texture's importer uses **Normal map**.
3. Assign those materials to the mesh renderers. Keep materials separate from the FBX so re-exporting the model does not replace your Unity material tuning.
4. Make child objects named **Collision_LeftPier**, **Collision_RightPier**, and **Collision_Top**. Add Box Colliders sized around the solid pieces. Leave a real empty gap under the opening. Use a careful static mesh collider only where primitive colliders cannot describe a necessary walking surface.
5. Add **EnterFromRoad** and **EnterFromTown** empties on clear ground past the door frame. Their forward direction should face the path the player will follow. Select each marker in the Scene view and verify its arrow direction.
6. Make a root object named **Order_Town** with a child collection of named empties. Include **Spawn_Order**, **Gate_North**, **Gate_East**, **Gate_South**, **Gate_West**, **Bank_Approach**, **Market_Approach**, **Guard_Post** markers, and the public crossing and arrival markers. Use unique IDs once scripts read them. Use short, stable marker names for exports.
7. Give every service at least one clear interaction spot. Bankers and vendors belong behind their fixtures, with the player approach marker on the public side. Assign role labels from NPC data so a banker displays **[Banker]**, a guard **[Guard]**, and a vendor **[Vendor]**.
8. Put the gate model and its collision children under your scene root. Drag the gate root from Hierarchy into **Prefabs/Environment/Order** to create the prefab. Work in Prefab Mode for changes that should affect all gates. Keep gate direction as an instance transform or on a parent marker.
9. Connect the **Order_Town** prefab or its graybox to the development scene's town anchor once the terrain script exposes that field. Try a short path from spawn to each exit in Play Mode, including a turn close to the frame.
10. For multiplayer integration, export stable town marker IDs and positions plus simplified walkable and blocking geometry to the server or place the graybox using the existing collision footprints. Test the same path against both Unity and the server. Update town geometry and its collision data together when the layout changes.

## 5. Build Order as a full town

1. Sketch four gates around a large enclosure. Draw the main routes before placing buildings. Make the bank face the center, keep the market on its own approachable street, and leave open space around the spiral.
2. In Blender make **Order_Plan.blend**. Use a collection per district. Create the boundary with blockout wall modules. Add simple camera views from the road and the center plaza to check scale.
3. Set wall height relative to the upper ring using the existing layout and the handoff as targets. Raise and extend the continuous perimeter kit instead of putting a second wall in front. Keep the big blue **ORDER** signs above the entrances.
4. Make reusable wall straight, inner corner, outer corner, tower, gate, and banner modules. Use snapping to place modules. Keep signs legible from the intended approach and give the backs a full board.
5. Block out the central spiral with two distinct stairs, one light and one dark. Define an inner radius, stair width and rise per turn. In a spreadsheet or script compute each tread angle from its index, then place wedges around the center at the matching height. Prototype one short stretch first.
6. Make the tread edges visible and add separate simple collision ramps or stepped collisions. Test in Unity with your player slope and step settings. Keep overhead clearance where paths overlap. Use rail or side trim along dangerous edges.
7. Lay out the upper walkable ring. Divide it into arc segments with even tops. Add supporting columns around the ring down to solid foundations. Leave stair openings clear and place garden trees away from the main ring walking lane.
8. Build the bank, market, welcome hall and an enterable house as individual kits. Make floor slabs, walls, roof and upper-floor stairs separate objects. Add one doorframe and a stair landing, then verify playable scale in Unity before decorating rooms.
9. Place the bank counter and teller stations with a generous public entrance. Put guards at gates, corners or entrances where they can be seen and approached. Add spawn and arrival markers on stable floors.
10. Export in district-sized pieces. In Unity, place meshes, colliders, service markers, lights and repeated props using prefabs. Check the town from all four exits, from the spiral base and upper ring, and from far enough away to judge the silhouette.
11. Walk the loop as each camera mode. Confirm doors, floors and stairs remain solid. Test glass from above and below with opaque floor occlusion. Use the lowest practical collider complexity and verify the collision boundary independently of the artwork.

## 6. Build Chaos as a connected underworld

1. Sketch a side view from the skull mouth down to the vendor hall and back up to the rear exit. Mark floor heights and stair runs before making the visible rocks.
2. In Blender make **Chaos_Plan.blend** and create collections for **Skull**, **SkullStair**, **LowerHall**, **RearPassage**, and **Dressings**. Use simple floor slabs and ramps for the first pass.
3. Model the skull from large 3D forms. Start with a rounded cranium plus jaw and cheek pieces. Block the eye shapes using two volume cutters and use Boolean Difference on a duplicate working mesh. Keep depth behind the eye sockets so the skull reads from the side.
4. Cut a mouth opening the player can use. Create separate rounded teeth and a jaw silhouette around it. Use simple static colliders around the head above the traversable passage.
5. Make both eye lava falls as narrow ribbon meshes starting inside the sockets. Give them vertical UVs. In Unity use a looping scrolling emissive material for movement, plus fall mist near the base. Keep walkable stairs and floor separate from hazard triggers.
6. Connect the upper skull landing to the lower cavern with a continuous stair and walking surface. Give the lower market bank, forge, vendor area, shrine and cake tree reachable paths.
7. Connect the same floor to the rear passage, ending at a separate stable surface location. Add markers for both arrival points and test their directions. Reserve room away from doors, walls, lava and drop-offs.
8. Model modular tunnel rock faces and ceiling arches over the traversable graybox. Place props and torch pools at turns. Use a colder moonlit approach outside and warm lava as an underground navigation cue.
9. Walk both routes from both directions, from the market and bank as well as the main spawn. Verify the Skull Gate mouth feels like a real exit, the rear exit remains accessible, and teleports land on supported floors.
10. Test Chaos with server state. Guards should respond according to the faction and location rules in the handoff. Verify both normal travel and arriving through a crossing or spell. Capture the skull from front and side and compare with the reference.

## 7. Prepare and rig the four characters

1. Practice on **one** species first. Import a reference image into Blender using **Add → Image → Reference**. Use orthographic front and side views to compare head-to-body ratio, silhouette, and feet. Keep the image in References.
2. Import the existing visual or your replacement FBX/OBJ. If making a new mesh, use simple forms as a blockout. Use spheres or subdivided forms for rounded heads and bodies. Add silhouette features only where they matter at gameplay distance.
3. Keep the species readable in silhouette. Ragdoll gets cloth, seams and buttons. Flame Skull gets a lighter bone silhouette and separate fire. Lizard gets the rounded snout, crest and tail. Ghost keeps a skull-like floating body with a taper. Use restrained expressions and test them under actual game lighting.
4. Make the mesh watertight where practical, recalculate normals, and clean obvious doubled vertices. Pose tests will reveal where shoulders, elbows, knees or tails need more supporting edge loops.
5. Create UVs and bake or paint maps. Export base color, optional roughness/metallic and normal maps separately. Keep flames and ghost surfaces on their own material slots so they can render with different transparency behavior.
6. Set the neutral pose, facing the selected export forward direction, with feet at the origin plane. In Object Mode apply scale to the mesh and armature before binding. Test scale with the same reference cube used on the town.
7. Add **Armature → Single Bone**. Set the armature to display **In Front** so you can see bones through the mesh.
8. In Edit Mode build root, pelvis, spine, chest, neck and head bones. Add one side's shoulder, upper arm, forearm and hand, plus thigh, shin and foot bones for grounded species. Use suffixes **.L** and **.R** and Blender's **Armature → Symmetrize** where useful.
9. Place elbow and knee joints where the mesh should bend. Add individual bones for the lizard tail. For Ghost, keep a compatible naming hierarchy for the parts you share and add taper bones instead of visible legs. Attach rigid Bone Skull pieces to their matching bones or give each piece full weight on its intended bone.
10. Select the mesh, then Shift-select the armature, and use **Ctrl+P → With Automatic Weights** for deforming meshes. Switch to Weight Paint and correct joints that pull nearby geometry. Rotate shoulder, elbow, pelvis and head in Pose Mode and inspect from front and side.
11. Add sockets or named child transforms for the right-hand held item, optional left hand, head effect and overhead nameplate. Keep collision on the Unity character root. Align equipment by socket transforms so changing a weapon does not require a new rig.
12. Export the rigged character and a single test animation first. Select mesh and armature for FBX export. Disable **Add Leaf Bones** if the exporter offers it. Export a stable skeleton and avoid renaming bones after Unity clips are wired.
13. Import into Unity. In the FBX **Rig** tab select **Generic** for the custom rig and apply. Rigged humanoid retargeting can be evaluated for compatible characters later. Preserve identical transform paths for clips shared across Generic rigs; otherwise author clips for the different rigs.
14. Make a **SpeciesDefinition** asset once the script exists. Set the name, visual prefab, icon, Animator Controller, materials, and optional effect references. Assign the same collider specification and movement rules for all four species. Let NPC guard and vendor roles choose a species visual and add role props separately.

## 8. Animate in Blender

1. Open the **Animation** workspace. Set the scene to **30 fps**. Select the armature and enter **Pose Mode**. Change the Dope Sheet to **Action Editor**.
2. Create an action named **Idle** and keep it saved using the action's fake-user shield if it is otherwise unused. Make frame 1 your relaxed pose. Select the relevant bones and insert a Location/Rotation/Scale key using the chosen keying set and **I**.
3. Move to frame 16 and add a small chest rise, head movement and shoulder movement. Copy the frame-1 pose back at frame 31. Play the loop and soften sharp direction changes in the Graph Editor. In Unity, trim any duplicated end sample if it causes a visible pause.
4. Create **Walk**. At frame 1 put one heel forward and the other foot pushing off. At frame 7 lower the pelvis into weight acceptance. At frame 13 bring the rear foot past the planted foot. At frame 16 mirror the contact. Add the matching second half through frame 31.
5. Animate counter-rotation through pelvis and shoulders. Let arms follow the stride with a slight lag. Check the planted foot in the side view. Tune the stride to match movement speed in Unity so feet do not visibly slide.
6. Make **Sprint** as a separate action with a faster step cycle, stronger forward lean and larger elbow drive. Add **Strafe** and **Backpedal** once the forward gait works. Put direction and speed in the Animator rather than multiplying the exported motion into position changes.
7. Make **CrouchIdle** and **CrouchWalk**. Lower the pelvis and head in the clip. Change actual collider height in code and require headroom before standing.
8. Split jumping into **JumpStart**, **AirLoop**, and **Land**. Use a small compression followed by a launch in JumpStart. Land with knees and shoulders compressing and recovering. Trigger landing from gameplay ground contact.
9. Make **Punch_Right** from a three-quarter view. At frame 1 start at guard. By frames 4–5 raise and draw the right shoulder and fist back. At frames 8–10 drive the whole arm forward and down across the body toward center. Add a slight torso turn and a recovery by frames 16–19.
10. Check the punch from the front, side, behind, and first-person camera. The right hand should arc from upper right down toward screen center in the viewmodel. In the world model, the shoulder, elbow and wrist should participate. Use a dedicated first-person animation when the world clip looks cramped in camera.
11. Make **Sword_Slash** with anticipation, a high starting blade, a downward strike and a readable follow-through. Keep the weapon attached to the grip socket. Use distinct **Axe_Chop** and **Pick_Mine** loops with a recoverable impact pose. Verify handedness from all F5 views.
12. Make **Cast_Start**, **Cast_Loop**, **Cast_Release** and **Cast_Interrupted**. Use different presentation for instant and timed spells. Magic timing comes from gameplay state, while a clip or animation event can trigger cosmetic sound, particles or a trail.
13. Add **HitReact**, **Death**, **SwimIdle** and **SwimForward**. Readable reactions need a clear recoil followed by recovery. Keep gameplay knockback in simulation, especially for remote characters. A Ghost can use a ripple and dip instead of grounded footsteps.
14. Give Briarback and other enemies named **Idle**, **Move**, **AttackWindup**, **AttackStrike**, **Recover**, **HitReact**, and **Death** clips. Let windup sell the timing and leave a separate compact loot pile after death. Use animal escape or idle variants as the roster grows.
15. Save optional taunts until the core animations work. Try a lizard tail flick, Ghost hover spiral, Ragdoll stitch check, and Flame Skull ember puff.
16. Export one action at a time until import is reliable. For animation-only FBX export, select the armature and use Bake Animation, with the active action and unrelated actions/NLA strips excluded from that export. Keep consistent rig and axis settings. Verify the first and last keyed frames in Unity.

[Blender keyframes](https://docs.blender.org/manual/en/4.4/animation/keyframes/editing.html) · [Blender Action and frame controls](https://docs.blender.org/manual/en/4.4/editors/timeline.html)

## 9. Configure the Unity Animator and effects

1. Select the FBX. In **Animation**, set clip ranges and name them clearly. Turn on **Loop Time** for idles and movement cycles. Leave it off for attacks, damage reactions, landing and death. Preview clips in the importer before wiring them.
2. In Project, create **Animator Controller → PlayerLocomotion**. Assign it to the Animator on the visual child of the player prefab. Leave **Apply Root Motion** off when the controller owns movement.
3. Add float parameters **Speed**, **MoveX**, and **MoveY**, bools **Grounded**, **Crouched**, **Swimming**, and triggers **Attack**, **Cast**, **Hit**, **Die**. These names are a proposed contract. Use the same names in scripts and controllers.
4. Make a base **Locomotion** state with a 1D blend tree using Speed. Add idle, walk and sprint at thresholds measured from actual controller speed. When directional clips are ready, use MoveX and MoveY to drive a directional blend. Tune transitions while watching side-on foot placement.
5. Add transitions for jumps, crouch and swim. Add attack and cast states using their own layer and an upper-body Avatar Mask if they should work while moving. Add death as a full-body state. For one-shot states, use exit time or a gameplay signal for returning to locomotion. Keep re-entry predictable.
6. Write **CharacterPresentation.cs** to map local input preview and authoritative actions to animator parameters. Replay remote attacks from replicated action state. Make input buffering, damage windows, reagent costs and cooldowns server-owned. Never award damage from a Unity animation event.
7. Add optional animation events for footsteps, weapon trail and sound. Use the frame of visual contact. Prevent repeated sounds when transitions replay or a remote event is delivered twice.
8. In the Ghost prefab, use a translucent URP material for its body and check its depth ordering against smoke, water and glass. Keep the face readable at a distance. Test in both shadow and bright sunlight.
9. For Flame Skull, add a child effect at the head socket. Use a small particle emitter or animated mesh with a short lifetime, upward motion, orange core and fading edges. Test emissive intensity with post-processing active. Keep the fire separate from collision and stop or soften effects when submerged as appropriate.
10. Put both characters into **ArtLab**, use a turning camera or rotate the character, and check ground contact, transparency, and whether attacks look correct at full speed. Once approved, assign the visual prefabs in character selection and verify no species can gain an advantage from its visible size.

[Unity Animator Controller](https://docs.unity.com/en-us/engine/6000.3/manual/animation-section/animation-mecanim/animation-animator-controller)

## 10. Set up the finite world, seed and streaming

1. Choose a world policy. For exact town placements between saves, use a fixed authored map with chunk streaming. For different routes and discoveries, use a finite map per seed with authored town kits and a seeded layout. Save either map's identity so it can reopen consistently.
2. Start with **one** test region and two seeds such as 317 and 842. Keep the main terrain sampling compatible with Conflict for the first server test. [WorldTerrain.cs](protocol/WorldTerrain.cs) has a shared base height function. [WorldGeneration.cs](protocol/WorldGeneration.cs) already varies parts of the layout. Decide which additional parts should vary only after verifying these.
3. Define one **WorldSettings** asset or configuration with world size or chunk bounds, spacing, stream radius, terrain layers, and prefab definitions. Use the baseline chunk width of 24 world units initially. Add world seed, generator version, and selected layout mode to the saved world header.
4. Standardize axes and origin. In Unity use X and Z for horizontal position and Y for elevation. Use stable world coordinates in saves and server messages. Keep model import conversion inside assets or a named adapter.
5. Implement **ChunkCoord** using floor division for world X/Z. For a chunk width of 24, X=-0.1 belongs to chunk -1. Test zero, exact boundaries and negatives before creating meshes.
6. Implement **WorldSampler** as a pure height/material query of coordinates, world settings, and generation version. Avoid global random state. If choosing variation, derive a repeatable seed per site or chunk from the world seed and integer coordinates. Use the same arithmetic and reference samples on client and server.
7. Implement **WorldLayout** before local chunk content. Choose bounds and major terrain, reserve level town footprints and safe entrance corridors, then place towns, crossings, ruins, and remote villages. Assign permanent IDs. Keep seeded geography and edited world state in separate data structures.
8. Connect destinations with a coarse route graph. Assign higher cost to steep slopes, water crossings and steep ravines. Pick corridors, then add bridges or passes where necessary. Test a route from each gate to services, to remote sites, and back. Clear the road footprint of tree collision and build plots.
9. Implement **TerrainChunkMesh**. For an N-by-N grid, make N+1 vertices per edge. Sample world coordinates for every vertex, including east and north borders. Use consistent triangle winding, UV scale and normals on adjacent tiles. Test with a contrasting seam material or debug lines.
10. Assign the mesh to a MeshFilter and the same supported surface to a MeshCollider. Use a separate visual layer for grass and props. Apply steep-slope collision and region rules in both the client and the server where they affect movement.
11. Implement **ChunkStreamer**. Convert player position to a chunk. Compute which coordinates are needed, queue nearest first, and unload outside a slightly larger radius. Build mesh data off the main thread when safe. Create and assign Unity objects on the main thread in bounded batches.
12. Prioritize the current chunk and nearby collision. On spawn and teleport, hold or recover player movement until the destination support is ready. Keep distant silhouettes cheaper than nearby terrain. Use a fog horizon or distant mesh ring to conceal the transition.
13. Keep building and excavation in saved deltas keyed by stable positions or IDs. The server produces authoritative deltas. The client regenerates the base, then applies edits. Unloading visuals must never delete saved walls or other state.
14. Persist the world header independently of new-world settings. Avoid upgrading a saved generator version silently. When replacing a map intentionally, create a new named save or migrate existing data with an explicit tool.
15. Test one seed twice and a second seed once. Compare terrain sample points, road endpoints, POI IDs and world bounds. Change one chunk with a known edit, unload it and return, then reopen the save. Check boundaries and paths near Order, Chaos, bridges, water and the world edge.
16. For graphics, tune **ArtLab** first. Start with one directional light and one global Volume. Set tone mapping and exposure, then fog and distant contrast. Iterate with a walking camera. Once the reference vista reads, apply the same settings to world scenes and profile shadow distance and foliage density.

## 11. Connect the Unity client to the current game rules

For the detailed hands-on sequence, open the [integration guide](UNITY-INTEGRATION.md#start-here). Start at **A** for the isolated local server and **B** for a real login. Then follow **C** for world data, **D** for inventory, **E** for spells, **F** for plots and clans, and **G** to bring your Blender art and gameplay together. Each section has a check that tells you when it is time to return to this manual or move on.

1. Open the [Unity integration guide](UNITY-INTEGRATION.md). The Unity project now compiles direct client code in **Scripts/Networking**, **Gameplay**, **Plots**, **Clans**, and **Inventory**. The current .NET 10 host still runs its original authoritative simulation. The Unity client talks to it directly.
2. Start the copied server from the fork root using **.\\Start-Server.cmd --save ".\\UnityPrototypeWorld.json" --generate-world --world-seed 317**. Keep a dedicated save for the Unity client.
3. In Unity, create an empty GameObject named **GameSession**. Add **LostshardGameplay**, drag **PlayerRoot** into its Player field, and set the host and port to match the server. Leave the WorldDev offline mode available while your login or UI scripts are being wired.
4. Add **GameplaySession** to GameSession and assign its **Player** field to PlayerRoot's Player Motor. In your login controller, generate and save a profile GUID once. Place the player at your spawn marker, call **ConnectAsync(profileId, playerName)**, and check for **NameRegistered**. Subscribe to **PresenceReceived** and **PlotStateReceived** before sending actions. Read the seed from **ReadPlotsAsync** and apply it when loading the game scene. Keep input disabled until your session controller has synced the spawn and received a valid response.
5. The session component sends ordered pose updates and applies server relocations. Hook **ConnectionFailed** to a menu notice. Build **RemoteEntityPresenter** for snapshots and handle reconnect and respawn screens. Spawn and remove visuals by server ID and interpolate movement. Use the direct API from the Canvas or input layer. For backpack-to-hotbar drag and swap, configure **InventoryHotbar** and **InventorySlotView** as shown in the [integration guide](UNITY-INTEGRATION.md).

6. Build a **LocalSessionHost** flow for solo once hosted local play works. Launch the same server protocol with a private save, receive readiness, then connect. Shut down only the server process this game launched. Keep solo and hosted user data in distinct saved locations.
7. Connect interactions one at a time. Begin with look targeting and interact, then combat and the Briarback. Follow with loot pickup, inventory and hotbar, contract payout, building supplies, placement and persistence. Test each request and denial using both a fresh and an existing profile.
8. Add authoritative inventories and transactions. Build drag/drop UI over the current state, send intended operations, reconcile accepted or refused actions, and render death drops from server results. Test full inventory, competing pickup, disconnect during a transaction and reopen.
9. Add the rest of the gameplay against the [handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md). Implement skills and reagents, chat and bound-stick casting, directional teleport and safe recalls, market and banking, alignment and guards, plots and access, clans and events. Give each group its own playtest before hiding it behind polished UI.
10. Create the Bootstrap menus for solo, join, host, character selection, settings and quit. Build **Escape → Resume / Settings / Help / Main Menu**. Help should show current bindings and cover harvesting, inventory, spells, buying and building. Test with keyboard and mouse alone.
11. Make the HUD readable in combat. Show only the essential state and retain access to skills, clan and plot details through panels. Use the Conflict spiral and title art from the project, and test UI scaling at small and large windows.
12. Verify authority with two clients. Test combat alignment, loot ownership, spell resource consumption, edits on claimed land, and world agreement. Treat cosmetic animation timing and weather as presentation to the extent game rules allow. When weather changes gameplay, replicate the state that affects it.

[Unity .NET profiles](https://docs.unity3d.com/6000.3/Documentation/Manual/dotnet-profile-support.html)

## 12. Blender keyboard refresher and a hands-on rig exercise

Use Blender's default keymap. Shortcuts act in the editor under your mouse. If a shortcut opens the wrong thing, move the pointer into the 3D Viewport, verify the mode in the upper left, and use F3 to search for the named action.

1. **View the object.** Middle mouse orbits, Shift+middle mouse pans, and the scroll wheel zooms. Numpad 1 shows front, Numpad 3 shows right, and Numpad 7 shows top. Numpad decimal frames the selection. Without a numpad, use the colored viewport gizmo or the **View → Viewpoint** and **View → Frame Selected** menu.
2. **Know your mode.** Tab switches Object/Edit Mode for the selected mesh or armature. For armature poses, select the armature and use the mode drop-down to choose **Pose Mode**. Use the drop-down if a shortcut conflicts with your keyboard or OS. In Object Mode you transform whole assets. In Edit Mode you change mesh points or the rig's rest shape. In Pose Mode you pose the existing bones.
3. **Practice exact movement.** Add a cube with Shift+A, hover **Mesh**, click **Cube**. Press **G**, **X**, type **2**, then Enter. Press **R**, **Z**, type **90**, then Enter. To cancel an unfinished transform, press Esc. Press **N** to inspect position, rotation and dimensions.
4. **Practice mesh editing.** With that cube selected, press Tab. On the top-row number keys press **3** for Face Select. Click its top face, press **I**, type **0.12**, Enter to inset, then **E**, type **0.20**, Enter to extrude that face. In other modes I can mean insert keyframe, so always read the active mode.
5. **Build a toy rig on a disposable copy.** In Object Mode use Shift+A → **Armature → Single Bone**. Select it and open **Object Properties → Viewport Display → In Front**. Press Numpad 1 and Tab to enter the rig's Edit Mode. Click the tip of the first bone. Press **E**, **Z**, type **0.35**, then Enter to add the next spine bone. Select a whole bone and press **F2** to rename it. Use the Item or Bone panel if your keymap uses F2 differently.
6. **Add a simple arm.** In the front view, extrude a side bone from the chest branch and place its end near the shoulder or elbow with **G**. Add the next connected bone toward the wrist and then a short hand bone. Switch to Numpad 3 and correct elbow placement front to back. Add **.L** to the side's bone names. If the joints look misaligned, select the endpoints in Edit Mode and move them before binding.
7. **Mirror carefully.** Put the armature origin on the character centerline. Select the side bones in Edit Mode and run **F3 → Symmetrize**. Inspect the operator options if it mirrors the wrong direction. Check **.L** and **.R** names in the Outliner or Bone panel.
8. **Attach the sample mesh.** Return to Object Mode. Click the mesh first; Shift-click the armature so it is active. With the cursor in the viewport, press **Ctrl+P** and select **With Automatic Weights**. For a rigid piece, attach it to a bone with full weight on one vertex group. If the entire mesh rotates rigidly when you pose the hand, check parenting and vertex groups.
9. **Test rotation.** Select the armature and choose Pose Mode. Select an upper-arm bone, press **R**, move the mouse a little, click to confirm, and see whether the mesh moves cleanly. Use **Alt+R** to clear that bone's pose rotation for the test, or **Ctrl+Z** to undo. Correct unwanted deformation in Weight Paint before animating.
10. **Make your first two keys.** Open the **Animation** workspace. Select frame 1 in the Timeline. In Pose Mode select the upper arm and forearm. Open **Pose → Animation → Insert Keyframe**, or press **I** with a transform keying set selected. At frame 10 rotate both bones to form a clear punch pose and insert another key. Scrub between the frames and verify each selected bone moves.
11. **Add recovery.** At frame 19 return the arm to the guard pose and key it. In the Dope Sheet inspect whether frame 1, 10 and 19 are present. Select a key and use **G** to move its timing, **Shift+D** to duplicate it, or X to delete it. Use **Space** to play and stop in the Timeline.
12. **Save the exercise and export only after a visual check.** In the Action Editor name it **Punch_Right_Test**. Export the small practice FBX and inspect it in Unity. If the clip is missing, check that you exported animation for the active action, then inspect FBX **Rig** and **Animation** import tabs. If the mesh has no keys, make sure you animated the armature in Pose Mode rather than moving the camera or selecting the mesh in Object Mode.

## 13. Test, build and hand over the game

1. Maintain one small acceptance save for each milestone. Keep seeds, generator version, expected starting state and expected actions in notes. Use fresh profiles for tests about newcomer behavior.
2. In the editor, start in **Bootstrap**, create a fresh named character and complete the first shelter loop. Check that starting inventory is empty. Reopen and verify the shelter, earned items and alignment.
3. Try the same loop with two Windows players on a private server. Include two clients approaching one loot pile, reconnect during travel, and movement through both entrances and plot boundaries.
4. Profile a development build rather than relying on editor FPS alone. Capture travel across several chunk edges, a busy market, a moonlit Chaos approach, and two different active regions. Track frame-time spikes, queue size, chunk memory and server tick time.
5. Fix the biggest actual profiled bottleneck first. Measure the same route and settings again after each change. Prioritize smooth input and stable frame time over adding distant detail.
6. Open **File → Build Profiles**. Add and activate a Windows profile. Confirm Bootstrap is first and required scenes are included. Make a development build, produce output in a fresh versioned folder, and launch from there. Ship the complete output folder together.
7. Package a matching tested server when enabling solo hosting in the Windows build. Check that this packaged client can start and close its own local server and creates its own save. If supporting a dedicated host, document the exact launch command and save path.
8. Make a release build after completing smoke tests. Test it outside the Unity Editor with a clean profile and without development tools open. Walk the first hour, test all F5 modes, rebind a control, enter both Chaos routes, and inspect roofs, stairs and glass.
9. Compare real in-game screenshots with both reference images. Include a running pose, the reference vista and the Chaos approaches. Record visual differences in the checklist, including species expressions, lighting, effects and terrain silhouette.
10. Update the [checklist](CHECKLIST.md) and [changelog](CHANGELOG.md) in the fork. Record additions, removals, fixes, the playable build location, test seed and known issues. Keep a local Git checkpoint. Replace a desktop shortcut only after the new release is verified and you choose to switch.

## 14. Copyable prompts for asking for help

Attach this manual and the [gameplay handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md). Pick the prompt for the chapter you are working through. Replace the bracketed text before pasting or reading it aloud.

### Prompt 1 · Create or open the project

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 1, step [number or step title]. Walk me through Unity Hub, selecting the Unity subfolder and version 6000.3.8f1, initial import, the Console, checking URP and the Input System, where to put assets and Blender source, and saving the three first scenes. Tell me how to verify I opened the Unity fork and what a successful import looks like. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 2 · Get moving in a small scene

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 2, step [number or step title]. Help me make the test room, size the CharacterController, place its Visual and ViewPivot children, create and bind the Input Actions asset, attach or configure the movement and camera scripts, and test WASD, jumps, menus and all three F5 views. Tell me which object belongs in each Inspector field and what I should see during Play Mode. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 3 · Make your first building in Blender

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 3, step [number or step title]. Walk me through making the first Order gate in Blender 4.4. Explain metric units, collections, the floor guide, pier dimensions, duplication, bevel, lintel or arch, UVs, materials, ground-level pivot, parenting and FBX export. Name the mode, exact keys, axis and values for each operation. Pause after the first pier, the opening and the first export. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 4 · Turn the model into a Unity prefab and mark a town

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 4, step [number or step title]. Show me how to import my gate, assign URP materials, add simple colliders, set clear entrance and arrival markers, make the prefab, and install it on the town anchor. Explain which steps are purely visual and which must match server collision. Help me verify the full opening is walkable. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 5 · Build Order as a full town

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 5, step [number or step title]. Guide me through planning Order before adding detail. Include the four exits, tall existing perimeter, blue signs, bank facing the center, market, guards, supported upper ring and separate light and dark climbable stairs. Walk me through building one modular piece at a time and testing its fit in Unity. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 6 · Build Chaos as a connected underworld

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 6, step [number or step title]. Explain how to graybox the connected cavern and both walkable exits, build a 3D skull with deep eyes and an open mouth, model the twin lava falls, place the vendor hall, bank, forge, shrine and cake tree, and check supported floors, stair headroom and safe arrival markers. Tell me which parts to build and test first. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 7 · Prepare and rig the four characters

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 7, step [number or step title]. Help me prepare one species from a reference and then repeat the workflow for the other three. Cover visible proportions, mesh cleanup, UVs and separate effect materials, neutral pose, adding and naming bones, mirroring, automatic weights or rigid binding, fixing one bad deformation, where to put sockets, and exporting a Generic rig to Unity. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 8 · Animate in Blender

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 8, step [number or step title]. Coach me through one action at a time using chapter 8. Start with naming the action and setting 30 fps, then tell me exactly which bones to select, frame to key, and pose to make. Cover idle, walk, sprint, crouch, jump, punch, weapon swings, mining, cast, hit, death and swimming in order of gameplay priority. Check the downward whole-arm strike from the side before we export. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 9 · Configure the Unity Animator and effects

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 9, step [number or step title]. Guide me through the FBX Rig and Animation tabs, looping flags, Animator Controller, parameters, blend tree thresholds, transitions, one-shot and upper-body layers, input and server-driven triggers, and the Ghost and Flame Skull materials. Have me verify one clip in the actual player prefab before adding more. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 10 · Set up the finite world, seed and streaming

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 10, step [number or step title]. Explain the fixed-map and finite-seeded options with examples from this project. Walk me through the world settings, seed and generator version, negative chunk coordinates, shared edge sampling, terrain colliders, stream radius, unloading, roads and town anchors, saved edits and two-seed verification. If scripts are available, show me where to configure each field and how to tell which phase works today. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 11 · Connect the Unity client to the current game rules

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 11, step [number or step title]. Walk me through the separation between the standalone .NET server and Unity, safely starting a fresh local save, the first handshake and spawn, receiving terrain settings, player presentation, and the first Briarback-to-shelter loop. Explain which actions the server owns and how I can verify a result using two clients before moving on. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 12 · Blender keyboard refresher and a hands-on rig exercise

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 12, step [number or step title]. Teach me the disposable practice rig in chapter 12. Assume I remember very little. Tell me where the pointer should be, which mode and view to select, and the exact keys to navigate, edit mesh geometry, add and mirror bones, bind and pose, and insert three keyframes. Wait while I confirm each visible result. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 13 · Test, build and hand over the game

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 13, step [number or step title]. Walk me through the clean-profile playtest, solo and two-player checks, identifying frame-time spikes, setting up the Windows Build Profile, launching outside the editor, shipping the complete build with the matching server where needed, recording a release entry and only then replacing the shortcut. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

### Prompt 14 · Copyable prompts for asking for help

> I’m building Lostshard - Conflict from the attached manual using the listed Unity and Blender versions. I’m on chapter 14, step [number or step title]. Help me turn my current blocker into a precise follow-up using this manual. Ask me for the chapter, step, app, version, screenshot, expected result and actual result. Write a short question I can read aloud or paste, then coach me through the smallest useful check. Use the default keymap or give the menu path if it differs. Give me one small action at a time for spoken guidance, describe the expected result, and wait at each checkpoint. I’m doing the edits myself. **This part is unclear to me:** [say what confused you and what is on screen].

Working directly in Blender and Unity does not spend Codex allowance. ChatGPT plan limits can vary by mode, and some ChatGPT and Codex usage can share an allowance. Check your Settings → Usage if you want to preserve room for coding later. [OpenAI usage guidance](https://help.openai.com/en/articles/20001625-understanding-chatgpt-and-codex-usage-limits)
