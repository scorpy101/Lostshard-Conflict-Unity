# Editing the Lostshard world

Open `Unity/Assets/Lostshard/Scenes/Lostshard Playtest.unity`. Stop Play before editing saved objects. Open **Lostshard > World Editing Guide** for selection shortcuts and the clean scenery view.

## The six hierarchy groups

| Group | What belongs here |
| --- | --- |
| `01 World - edit scenery` | Saved Order town, resource nodes, terrain generator, district generator and world presentation. |
| `02 Character and camera` | Player controller and main camera. Character art lives in saved skeleton prefabs. |
| `03 Lighting` | Sun. |
| `04 Interface - screens` | Login, HUD, saved inventory interface and EventSystem. |
| `90 Game systems` | Existing GameSession and gameplay components. |
| `99 Reference markers - not town controls` | Empty Order and Chaos location markers. |

These groups are folders, not world-moving handles. Leave their position/rotation at zero and scale at one. The cleanup preserved all existing object names, positions and gameplay references.

**Order Anchor and Chaos Surface Anchor are only reference points.** Moving an anchor does not move a town, its services or collision. The actual saved town is `01 World - edit scenery / Order - authored`. Chaos is generated during Play by `Authored Lostshard districts`; it does not yet have the same saved editable town prefab as Order.

## Start with small visual edits

1. Click **Order town: select and frame** in the guide, then expand `Order - authored`. Select a building, sign, garden object or material. F frames a selection; Alt + left drag orbits in the Scene view.
2. Change a material or a small decorative object first. Ctrl+Z undoes the edit; Ctrl+S saves the scene. Prefer a duplicated material when only one object should change, since shared materials affect many objects.
3. Press Play and inspect it at player height in first person and F5. Stop Play before making the saved version of a change. Most changes made during Play disappear when it stops.
4. Scene overrides affect this scene instance. Apply prefab overrides only when you intend to change the reusable source prefab. Do not rerun older setup tools for routine art changes.

**Clean scenery view** hides the UI canvases and camera/hand objects only in the Scene view and switches off gizmos. Game objects stay active, and the Game view still renders the UI. **Show interface and editor helpers** restores those objects for UI editing. Scene visibility is an editor aid, not an asset deletion.

## Where the editable parts live

| Change | Location / limitation |
| --- | --- |
| Order buildings, signs, garden | Scene `Order - authored`; source `Assets/Lostshard/Art/Order/Order Town.prefab`, adjacent Materials folder. Preserve current saved scene overrides. |
| Ground appearance | `Assets/Lostshard/Art/Order/Materials/Order and wilderness ground.mat`. This is the current `World` terrain material override. |
| Generated trees, decorative rocks, ground cover | `Assets/Lostshard/Environment/Lostshard Environment Profile.asset`; generation settings on `World`. Changes can affect wide areas. |
| Mineable stone/ore | `Editable wilderness resources`, each node's `Resource visual` child. Keep root resource IDs and positions. A decorative environment rock is not automatically mineable. |
| Skeleton, controllers, native arms, effects | `Assets/Lostshard/Characters/Skeletons`. Edit saved prefabs/materials/controllers; retain original Meshy FBX files. |
| Held tools and weapons | `Assets/Lostshard/Characters/Skeletons/Held Items`, including `Held item catalog.asset`. |
| Inventory panels/tabs/layout | Saved `Editable Lostshard UI` and `Assets/Lostshard/UI/Inventory/Inventory Workspace.prefab`. |
| Terrain, Chaos, remote players, placed structures | Generated/presented by existing components during Play. Editing transient generated children does not author a permanent world. |

The grey empty space around Order in Edit mode is expected: terrain and surrounding districts are generated during Play. The saved Order architecture remains editable outside Play.

## Changes that need a matching gameplay update

Material colors and purely visual detail are good first edits. Moving solid buildings, walkable surfaces, railings, services or resource roots requires coordinated client/server data. Unity collision alone does not update authoritative server collision.

- Structural Order collision is exported to `protocol/Assets/order-authored-collision.bin`; saved decoration collision also uses `order-decor-collision.bin`. Keep service coordinates aligned and preserve the open stair landings.
- Resource roots correspond to authoritative indices/locations and the server depletion bitmask. Replace their visual children while preserving node IDs and positions; relocating them needs a server update.
- Do not use an original world save for layout experiments. Existing-save migration into the current town has not been accepted.

The Stone node 4 pilot is now saved under `Editable wilderness resources`, using `Assets/Lostshard/Art/Resources/Stone outcrop.prefab` and its adjacent mesh/material. The new tool clips and Meshy donor live under `Assets/Lostshard/Characters/Skeletons/Animations/Meshy`. Keep node IDs and source FBXs intact. Phase 11 extends this accepted family across stone/ore nodes and adds saved berry bushes; keep editing the saved resource prefabs/materials. The next review is the actual B building plan and its held tools/creature feedback. See BUILDING-PLAN-GUIDE.md.

The [visual development plan](VISUAL-DEVELOPMENT-PLAN.md) and [animation checklist](ANIMATION-ACQUISITION-PLAN.md) track later work and acceptance.

## Restore point

Before this cleanup: `Unity/Temp/restore/WorldOrganization/before.zip` and live scene copy `before-current.unity`. Restore only with Play stopped and after saving any later work separately. These restore copies are local development files, not a replacement for version control.
