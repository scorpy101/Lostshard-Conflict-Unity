# Unity development plan

The active scene is **Lostshard Playtest**. Open it through **Lostshard > Play Lostshard**. The standalone game remains the reference for rules and art.

## Current work

- [x] Add server-saved 27+9 inventory slots, a persistent cursor, stack movement, splitting and dropping.
- [ ] Verify the new inventory UI and hotbar in Unity Play Mode after restarting the server.
- [x] Reject new item awards when the 36 slots and saved cursor have no room, while preserving older carried totals during migration.
- [ ] Integrate chests with slot-to-slot transfers and give full-inventory actions a specific notice instead of a generic save failure.
- [x] Remove the overlapping Chaos skull prefab and export one entrance mesh with eye lava.
- [x] Widen Order in the shared server and Unity layout, then regenerate district geometry.
- [x] Show carried inventory and owned tools; equip axes and picks from the nine-slot hotbar.
- [x] Show progressive tree cuts, a felled stump, and server-backed timber collection.
- [x] Correct the blue gate lettering and bank symbol in the Unity district export.
- [x] Show the current Briarback contract stage and Chaos direction in the HUD.
- [ ] Check the raised signs from both directions in the actual game camera.
- [ ] Rework Order's block shaped pillars and perimeter art with approved stylized assets. The shared layout is now 1.68× wide and 1.58× deep, but the voxel landmark silhouettes are still angular.
- [ ] Walk Order's gate-to-bank, gate-to-market and spiral exits in Unity; keep clear paths while replacing the perimeter stone and pillars with smoother modular meshes.
- [ ] Complete a live contract, banking, shelter purchase and plot placement playtest.

- [x] Stream authored Order and Chaos district meshes and materials.
- [x] Add a surface Chaos fortress around the existing skull and underground refuge. The walls use dark basalt and bronze trim. Lava flows from the skull use an animated shader. Flatten the fortress interior in the shared terrain rules.
- [x] Export sign artwork and correct horizontal UVs for drawn lettering.
- [x] Display server wildlife, add practice and collection input, and expose skills and existing services.
- [ ] Visually review the new fortress in the actual game camera and walk its entrances. Surface wall collision is currently client-side.
- [ ] Verify character appearance and signs from both sides in Play Mode.
- [ ] Complete an end-to-end multiplayer playtest with a fresh save.

## Next milestones

1. **Playable economy** — verify contract acceptance, creature encounters, collection, banking, supplies and plot claims against the server. Add clear route markers and feedback where needed. Plot claims are currently free under the server rules. The first shelter purchase provides materials.
2. **Property and clans** — verify placement and removal, persistence after restart, clan invitations, permissions and shared property.
3. **Skills and spells** — expand the spell interface and verify skill progression, costs, cooldowns and feedback for each supported spell.
4. **Dungeons and towns** — add a guided dungeon route, rewards and repeatable encounters. Review Chaos underground access, surface architecture, collision and materials against Order.
5. **World seeds** — move towns to seed-selected sites only after defining shared placement, terrain flattening and minimum separation rules on both server and client.
6. **Environment art** — integrate purchased vegetation and terrain assets where appropriate, with performance and collision checks.

## Playtest checklist

Stop Play Mode and restart the local server to load the updated Order layout rules. Open the scene and press Play, then connect to the server. I opens the backpack, C crafting, L property, N clans, V services and K skills. Select Gather or an axe and left click a tree to chop. E collects nearby fallen wildlife or timber. F5 changes camera mode.

At a Chaos passage, use V and **Use Chaos passage**. Bank actions require being near the bank. The server validates actions and saves progression. Claim a plot outside protected town areas before placing blocks.

## Verification

The Unity scripts, server and preview exporter compile. District data was regenerated for the wider Order footprint. [The inventory smoke test](tests/InventorySmoke.ps1) covers stack movement, splitting, save reload, drop and full capacity. A separate network handshake/read check passed. Full Unity Play Mode movement, item use and multiplayer acceptance tests remain open.

