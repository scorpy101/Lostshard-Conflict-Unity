Current modular kit: see [MODULAR-BUILDING.md](MODULAR-BUILDING.md). Craft and equip the new Building Plan, hold RMB for its radial picker, T for tier and R for compatible rotation. The historical B/material-driven cell prototype below remains for compatibility; it does not describe the phase-14 item workflow. Use matching phase-14 clients/servers for module saves.

# Building plan: current prototype

Run `tools/Launch-AuthoredPlaytest.ps1` for the new Windows review build, or open `Unity/Assets/Lostshard/Scenes/Lostshard Playtest.unity` and connect to the matching current server. Existing inventory, plot permissions, resource costs and persistence remain authoritative.

- **B** opens the piece menu. Pick Foundation, Wall, Doorway, Window wall, Roof slope, Stairs, Crafted door or Floor / ceiling, and Wood, Stone or Clay where applicable.
- **R** rotates the preview by 90 degrees. Aim at terrain or an existing building surface. Tiles snap to a 2.25 metre grid (three existing 0.75 metre cells).
- **Left click** places a green preview. A red preview gives a reason: protected land, overlap, insufficient materials, lack of support or range. The server validates again and saves the whole piece atomically.
- **E** opens/closes a door while aiming at it. Put one crafted door into a matching empty doorway; it occupies all three vertical door sections.
- **Right click** removes an aimed cell through the existing removal/refund rules. This is currently cell removal, not whole-piece demolition.
- **Escape** exits the plan. Selecting a hotbar slot also exits. Selecting existing building materials starts the plan instead of holding a cube.

| Piece | Current material cost |
| --- | --- |
| Foundation / floor | 9 planks, stone blocks or terracotta |
| Wall | 12 selected blocks |
| Doorway | 9 selected blocks |
| Window wall | 10 selected blocks + 2 glass blocks |
| Roof slope | 9 planks |
| Stairs | 12 planks |
| Door | 1 crafted door |

Build outside Order/Chaos protection, on land you can edit. Foundations touch terrain or adjacent construction. Floors and higher parts need contact with existing structure. Sloped roofs and stairs have shaped collision shared with authoritative sight/landing checks. This is a working first construction kit with simple replaceable art. It does not yet implement Rust structural stability, upgrade tiers, roof corners, triangle foundations, whole-piece demolition or a new chest-placement interface. Existing chest/container systems are preserved.

The menu is saved under `Editable Lostshard UI`; materials and the held plan are in `Assets/Lostshard/Art/Construction`, with `Construction palette.asset`. Runtime generated block children are presentations of saved server data. Change the palette/prefab for art; do not hand-edit transient children as permanent world edits. `BuildingPlanSetup` is a scoped authoring helper, not a routine installer to run over later saved edits.

Use `_codex_build/world-feedback11/review-world.json` for experiments. A small 63-cell test assembly is near world X=94, Z=-92. The original movement-sync world and player profiles were not migrated. New window, roof, stair and tall-door material IDs require the matching phase 11 server/client; do not open this review save with an older binary.

Plot boundary notices use saved named Order/Chaos areas and existing claim coordinates. Custom claim labels can be authored on `GameSession > PlotBoundaryNotifications`; unnamed claims say `Plot X, Z`. Network-persisted player plot renaming remains future work.
