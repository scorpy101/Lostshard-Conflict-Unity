# Modular construction — phase 14

Status: implemented development checkpoint. Scripted Unity/server checks passed; final build details and remaining manual acceptance are in IMPLEMENTATION-PHASES.md.

## Playing

Use `Unity/Assets/Lostshard/Scenes/Lostshard Playtest.unity` and the matching phase-14 server. The existing title screen can host a solo world or join the standalone server. Editor solo hosting resolves `_codex_build/modular-building14/server/Lostshard.Server.dll`.

Craft **Building Plan** at the bottom of the existing Crafting recipe list for **2 planks + 1 stick**, then drag it into a hotbar slot and equip it. The saved inventory item is separate from construction materials.

- Hold **RMB** for the radial picker; point at a piece or use the wheel, then release to select.
- **Tab** cycles the five categories; category buttons also work. **T** cycles Wood / Stone / Metal.
- **LMB** places the preview. Blue is valid; red shows a rejection reason. The server makes the final decision.
- **R** rotates free foundations or cycles a compatible orientation on a socket. Roof joins select complete compatible edges.
- **Escape** closes the picker or hides the preview until LMB/RMB resumes it.
- **E** toggles an aimed door. **U**, while holding a plan, upgrades the aimed piece one tier.
- **Delete**, while holding a plan, removes an aimed piece with no dependents. There is no refund. Remove inserts/children first.
- Move toward a ladder with **W** to climb, **S** to descend, or Space to leave it.

The picker keeps movement and simulation running, suppresses camera look/attacks/placement, and captures the wheel. Unequip, inventory, death, disconnection and component teardown close it and restore the relevant input state.

## Saved authoring assets

`Unity/Assets/Lostshard/Art/BuildingV2` contains 66 saved prefabs and rendered icons: 22 kinds in Wood, Stone and Metal. Floor modules also serve as ceilings and flat roofs. The only roof infill is the right-triangle Gable; there are no assembled roof assets or shutters/glass inserts.

- `Materials` / `Textures`: nine original procedural albedo/normal pairs, shared URP materials and blue/red preview materials. Metallic and smoothness use material values. The textures are original local work; no paid assets or generation credits were used.
- `Meshes`: combined visual meshes, shared simple convex collision meshes and separate double-door leaves.
- `Prefabs`: editable mesh/material/collider children and named snap-socket markers. Most pieces use one renderer; doors retain independent hinges/leaves. Twenty-two renderer references share identical visual mesh assets across tiers; different plank/masonry/grille geometry remains separate.
- `BuildingPlan`: curled blue parchment, architectural drawing texture, capped wooden rollers, saved physical prefab and inventory icon.
- `Modular building catalog.asset`: prefab/icon/preview references. Art edits belong in saved assets.
- `Unity/Assets/Lostshard/UI/Building/Building picker.prefab`: editable ring, piece slots, center labels and category buttons. Its scene instance is under `Editable Lostshard UI`; gameplay references are on GameSession.

The native skeleton prefab retains its existing arms, animations and grip settings; only the Building Plan prefab reference was updated.

Authoring sources are `Unity/AgentScripts/ModularBuildingArt.cs` and `ModularBuildingSetup.cs`. These are scoped installation/generation tools, not tools to rerun over later authored changes. The installer refuses an existing picker. The art generator deliberately updates its own generated kit only. Original V2 references remain untouched at `C:/Users/User/Desktop/Lostshard_Building_Assets_v2`.

## Rules and compatibility

Square pieces are 3 m; full/half walls are 3/1.5 m; foundations are .75 m deep; walls are .25 m thick; triangular decks have 3 m equilateral edges. Roof rise/run is 1 (45 degrees), using the request's starting standard rather than the reference pack's optional .65 pitch. Floor thickness is .24 m. Module pivots are at their top deck/base wall planes, centered horizontally; triangle pivots use the centroid. Pitched roof pivots are centered in plan at the low-edge elevation. Material changes preserve occupied space and sockets.

`protocol/ModularBuilding.cs` is the canonical shared geometry, socket/edge, recipe, health and tier definition. Its Unity mirror is checked byte-for-byte. Balance costs and health are configurable there; the server is authoritative. Current Wood/Stone costs by kind are 12/8 foundations, 10/5 full/half walls, 8/7 doorway/double frames, 8 window walls, 8/5 floors, 9/6 roofs, 12/14 stairs, 10 ramp, 3 pillar/beam, 4 railing/ladder, 5/8 doors, 3 inserts and 5 gable. Metal uses twice that many existing Iron resources. Wood uses Planks; Stone uses StoneBlocks. Upgrades pay the next tier's cost and restore its maximum health.

There is no new structural simulation: a non-foundation needs a compatible saved parent socket/edge, and a foundation needs suitable terrain. Deleting a supporting piece with children is rejected. Closed and open door collision are authoritative; occupied sweeps and blocked destinations are rejected. Hull tests allow only the small intentional material-independent seams needed at structural joints.

The existing ConstructionStore lock, inventory ledger/reconciliation, plot permissions, revision protocol, atomic save and rollback are reused. Modular snapshots use actions 40–45 and groups of four ordinary wire records, retaining the existing packet header. Client polling uses the same world revision and suppresses unchanged snapshots. A `Modules` field is added to the existing world JSON; old Blocks and plots remain intact. Ownership, tier, health, parent, position, rotation and door state persist. The plan is an appended inventory/equipment value with a saved profile count; drop/death/recovery retain it.

Use matching clients/servers for module saves. An old server does not understand the added save field and could discard it on its next save. No original-world migration has been performed or accepted.

The existing atomic rename now retries transient Windows access/sharing failures for at most 150 ms; permanent failure still returns SaveFailed and rolls back. No alternate save file or second inventory transaction is introduced.

## Evidence and review files

- `tests/ModularBuildingSmoke.ps1 -Matrix`: 66 piece/tier placements; acute triangle walls, railing corners and pillar joints; square/triangle roof edge combinations; item recipe/costs, duplicates, upgrades/health, inserts, door occupancy/open-state reload, ownership/parent persistence, transient sharing retry, permanent save rollback, revision caching, plot protection and death-bag recovery with a replacement Plan.
- `tests/BuildingPlanSmoke.ps1`: legacy construction regression.
- `tests/InventoryInteractionsSmoke.ps1`: legacy inventory regression.
- `Unity/AgentScripts/TestModularConnect14.cs`, `TestModularLive14.cs`, `TestModularHouse14.cs`, `TestModularControls14.cs`, `TestModularFinalInput14.cs` and `ValidateModularColliders14.cs`: scripted Play Mode / prefab checks. These are development probes, separate from runtime code.
- `tests/ModularBuildingNetwork`: second protocol client, foreign-edit denial, unchanged revisions, remote held-plan presentation and exactly-once concurrent placement/debit. This is not two graphical clients.
- `tests/ModularBuildingPlayerSmoke.ps1`: headless Windows startup and packaged solo-server lifecycle; not standalone graphical playtesting.
- `_codex_build/modular-building14`: matching player/server, isolated copied review world, test saves, rendered benchmarks, screenshots and JSON reports.
- Restore sources: `Unity/Temp/restore/ModularBuilding14/before.zip`, original on-disk scene and skeleton prefab copies. This is a scoped restore; preserve subsequent work before restoring.

Run `tools/Launch-AuthoredPlaytest.ps1` for the Windows review build. In that isolated world the house is near X=-90, Z=-75; an authorized review operator can use `/tp self -90 0.954 -75` to enter its ground floor. The original world has not been migrated.

Remaining acceptance: manual art/placement/door feel; two graphical client views; long-session, large-building and real-latency checks. Health and upgrades are authoritative, but modular siege damage/repair and structural collapse were not added to this task. Do not equate scripted checks or headless startup with manual/standalone gameplay acceptance.

Scoped Git checkpoint: `codex/modular-building14-checkpoint` records the pre-task versions and final changed files/new kit. The active branch and staged index were left unchanged. It depends on the existing workspace; use it for review/selective restore and preserve later work before restoring.
