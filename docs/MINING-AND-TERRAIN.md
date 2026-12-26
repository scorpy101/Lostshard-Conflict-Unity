# Mineable rocks and building pads

The current map has 330 mineable deposits. All free-standing scenery rocks now use saved variants of the supplied FantasyEnvironments Stone1, Stone2 and Stone3 prefabs. Original source prefabs, meshes and textures remain untouched. The variants live in `Unity/Assets/Lostshard/Art/MiningRocks` with editable URP materials:

- Neutral gray: stone or loose stone.
- Rust orange: copper.
- Dark slate: iron.
- Charcoal black: coal.
- Earth brown: clay.

Equip a pickaxe and left-click. Existing resource yields, inventory caps, mining skill and tool requirements remain: wooden pick for stone/coal, stone pick or better for copper, copper pick for iron. Depleted rocks disappear, including their colliders, and normally recover after 45 seconds. Saved building pads and overlapping buildings keep cleared deposits from respawning through construction. Branch pickups look like fallen sticks; berry bushes remain bushes.

To level a site, equip a **Building Plan**, keep a **pickaxe in your inventory**, stand outside the work area, aim at bare ground and press **G**. This creates a **4.5 × 4.5 m flat pad**, with a 1.5 m blended edge on each side. The height comes from the selected ground point, snapped to the terrain grid. It is a normal building tool; admin mode is not required and it consumes no construction materials.

Level before placing foundations. Mine nearby rocks and fell trees first. The server rejects protected town/service/river/spawn terrain, foreign plots, occupied work areas, existing buildings/excavations and changes greater than 1.5 m. A one-second cooldown and a maximum of 512 saved patches bound the operation. Clearing a larger building site can require more than one pad before construction begins. This is surface grading, not freeform underground sculpting or an undo tool.

Leveling saves with the existing world. New clients and server use matching protocol 56; older clients fail the compatibility check. The terrain mesh, collider, placement checks and server ground support use the same interpolated surface. Original saves have not been migrated or changed by testing.

Use `tools/Launch-AuthoredPlaytest.ps1` for the updated Windows player and isolated copied review world in `_codex_build/rocks17`. Evidence and remaining manual acceptance are in phase 17 of IMPLEMENTATION-PHASES.md.
