Integration update: phase 13 now connects these sources in Unity and adds a temporary chicken. See `docs/MOBS-AND-START-MENU.md` at the repository root. The acquisition-only notes below record the earlier phase 12 state.

# Meshy mob animations - acquired 2026-12-26

Downloaded from the user's existing Meshy web workspace. The visible balance stayed **1,325 -> 1,325: zero credits spent**. All four bundles include a rigged, skinned FBX, animation clips, base color, normal, roughness and metallic textures. ZIPs are preserved alongside extracted folders. Original `Unity/Mobs` files are untouched.

| Mob | Clips | Rig bones | Mesh triangles | Contents |
| --- | ---: | ---: | ---: | --- |
| [Wolf](Wolf-animated.zip) | 5 | 32 | 10,000 | Idle, walk, run, alert, death |
| [Rabbit](Rabbit-animated.zip) | 5 | 26 | 10,000 | Idle, run/gallop, hop, sniff, death |
| [Goblin](Goblin-animated.zip) | 6 | 46 | 10,000 | Idle, walking, running, right jab, hit reaction, death |
| [Zombie](Zombie-animated.zip) | 7 | 46 | 10,000 | Idle, walking, running, attack, hit reaction, death, zombie scream |
| Chicken | 0 | - | - | No suitable bird animations acquired from Meshy |

The supplied originals are static/unrigged meshes with 735,618-934,364 triangles. Separate zero-credit 10K triangle remesh copies were created and auto-rigged through the web UI. Wolf/rabbit use Quadruped Dog rigging, then species-specific presets. Goblin/zombie use Humanoid rigging and the **Unity Humanoid** export template. The FBX armature happens to be named `SmartRigArmature`; the UI's separate Smart Rig beta option was not used.

`inspection.json` records actual Blender FBX import results for all five originals and four animated exports. `manifest.json` includes exact FBX clip names and SHA-256 checksums of the archives. Verified: four readable FBXs, 23 nonzero-length actions, one weighted mesh per export and the counts above. Browser previews were viewed; these are source checks, not Unity gameplay or final deformation/contact acceptance.

## Import and integration next

1. Copy each extracted FBX/texture set into a separate saved `Assets/Lostshard/Characters/Mobs/<Mob>` folder, preserving these incoming originals.
2. Use **Generic** animation import for wolf/rabbit and **Humanoid** for goblin/zombie, and verify Avatar mapping. Animal clips require matching bone hierarchies; Unity Humanoid retargeting does not automatically retarget animals.
3. Author saved URP materials and prefab settings; validate scale, foot grounding and skinning. Loop idle/locomotion; keep attack/hit/death non-looping. Use in-place/root-motion-off presentation with existing server-authoritative movement.
4. Hook saved controllers into existing wildlife presentation/AI. Synchronize actual hit timing; importing animation alone does not implement damage or behavior. Test on an isolated world/profile before replacing live presentations.

No Unity scene, gameplay, networking, server save or character setup was changed in this acquisition pass. The files are **not integrated in-game yet**.

## Remaining animation gaps

- **Chicken:** needs a suitable bird rig and authored idle/walk/run/peck/startle/death. Do not force human or quadruped motions onto it. Meshy's Smart Rig beta is not a promise of compatible bird preset animations.
- **Wolf:** the retrieved species library lacks a bite preset and dedicated hit reaction; author a compact bite/recoil or acquire a compatible licensed donor separately.
- **Rabbit:** dedicated hurt motion remains open.
- **Zombie:** its walk/run are generic Meshy locomotion; its attack is a generic candidate. A proper undead gait/swipe still needs visual review or custom work.

No paid API animation, paid rigging or Text/Video to Motion request was submitted. Do not initiate paid follow-up tasks without the user's explicit credit approval.
