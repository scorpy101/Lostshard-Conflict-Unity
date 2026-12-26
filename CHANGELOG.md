## 2026-12-27 - GitHub sharing package

- Published the separate public Lostshard-Conflict-Unity repository with Git LFS for large art and exclusions for local review saves/logs/backups.
- Added current Unity checkout/server setup and Windows release download instructions; historical standalone instructions remain below them.
- Published the existing phase-19 Windows player ZIP with its matching server; this sharing pass does not change gameplay or establish new manual-playtest acceptance.

## 2026-12-27 - First-person view rigs and chicken death (phase 19)

- Direction-independent camera-relative native first-person animations on Blue/Grey/Red, preserving world locomotion, equipment grips and side jab.
- Editable grounded chicken side-fall and held corpse pose; live death, loot removal and same-ID respawn verified.
- 504 controlled pose checks and native motion checks pass; updated playable-scene Windows build/startup checked. Manual feel and graphical multiplayer remain open. See phase 19.

## 2026-12-26 - More wildlife and hit feedback (phase 18)

- Increased seed-317 populations from 126 to 182 total and 70 to 126 daytime-capable, including 12 goblins and 47 rabbits. Added safe meadow animals and mixed outer approaches; preserved original IDs/homes, protection and loot behavior.
- Added rounded saved mob aim capsules and server capsule hits, stronger recoil and clear red flashes on nonlethal/killing hits for all five creatures.
- Added safe authoritative player knockback with slope fallbacks, smooth controller movement, editable mild screen redness and a small camera kick; FOV unchanged.
- Server and live Unity checks pass on isolated review data, including a real goblin/player exchange. Corrected playable-scene Windows package and matching server startup pass. Launcher and Editor use the combined output; manual feel/graphical multiplayer review remains open. See phase 18.

## 2026-12-26 - Supplied mineable stones and terrain leveling (phase 17)

- Replaced non-mineable scenery/placeholder rocks and generated outcrops with 330 shared mineable deposits using supplied Stone1/2/3 shapes, editable resource-colored URP variants and matching hit boxes. Original assets preserved; branch pickups now look like sticks.
- Added Building Plan G leveling with saved 4.5m pads, blended edges, pickaxe requirement and authoritative protection, obstruction, slope, occupancy and save-rollback checks. Cleared rocks stay hidden beneath saved pads/buildings.
- All-330 server checks, real Unity mining/G/foundation input, collider matching, a second network connection and updated Windows startup passed. Manual feel/graphical multiplayer acceptance remains open.

## 2026-12-26 - Building damage, test materials and FOV (phase 16)

- Axe/pick hits damage editable modular buildings; destruction drops paid costs and upgrade costs through existing E-to-loot bags. Attached support descendants are removed/refunded atomically. Free pieces have no salvage; older pieces fall back to their current-tier recipe.
- Added operator-only `/buildmode on|off`, owner Services buttons and a Building Plan/axe/pick test kit.
- Added editable title/backpack FOV settings (55-100, default 75), local persistence and reset.
- Server, scripted Unity interaction/reload, inventory and packaged startup checks pass. Windows build succeeded with no errors and two existing grass-shader warnings. Manual visual/feel acceptance remains open.

## 2026-12-26 - First-person side jab follow-up (phase 15)

- Reworked the rejected first-person punch into a compact straight stroke from the right side to the crosshair, with saved native closed-fist poses and a stable wrist/forearm on all three skeletons.
- Removed overlapping old punch motion during view transitions. Preserved standing idles, jump centering, equipped actions, world animation and modular construction.
- Unity 2,646-sample path/contact/skin checks and 27 jump checks pass; all proximal forearm cutoff samples stay offscreen. Manual visual/feel acceptance remains open. No new standalone rebuild. See phase 15.

## 2026-12-26 � Modular construction checkpoint (phase 14)

- Added 66 editable Wood/Stone/Metal building prefabs/icons, original shared material maps, triangle/roof/structural modules, functional doors and separate window inserts.
- Added the physical craftable Building Plan, hold-RMB radial categories, material selection, reusable blue/red previews and compatible edge/socket placement.
- Extended existing server/inventory/plots/saves with atomic modular placement, upgrades/health, ownership, doors, parent protection and persistence; retained legacy construction and carried-stack recovery.
- Added ladder movement, tested stairs/open landings, robust Plan drop/death recovery and bounded retry for transient Windows save-rename locks.
- Passed 66-variant/joint server checks, legacy regressions, Unity house/input/collider checks, second-protocol-client/concurrent placement and restart tests. Windows build and headless/packaged-host startup passed; manual art/feel and two graphical-client acceptance remain open.
- Launcher and Editor solo hosting use the isolated phase-14 review build/world. Original saves and supplied sources remain untouched. See docs/MODULAR-BUILDING.md and the phase checkpoint.

# Lostshard - Conflict changelog

`+` Added, `~` Changed or fixed, `-` Removed.

## Unreleased

### Supplied standing idle and first-person aiming - 2026-12-26

- Blue/Grey/Red use supplied two-second Meshy Idle_9 when standing, through saved looping clips with individual ground calibration.
- First-person bare fists jab straight along camera center with forward-facing knuckles and editable reach/timing. Jump hands center horizontally as a pair, preserving native poses.
- Unity keyboard transitions, 594 jab samples, 27 jump samples and native skin checks passed on separate review data. Current Console clean. User feel acceptance remains open; no updated standalone build. See phase 14.

### Animated mobs and start menu - 2026-12-26

- [CHAR-08] Connected four Meshy rigs plus a temporary native chicken to server-driven wildlife movement/attack/hurt/death/looting; added native-bone animal reaction fillers. Zombie now uses melee. Original models/save IDs retained.
- Added a saved editable cover with Singleplayer/Create World/Multiplayer, remembered display name and F10 return. Separate worlds use the existing server/save systems and authored map.
- Added canonical registered-name recovery for existing profiles, preserving identity and server rename cooldown. Steam remains future work.
- Rig, live goblin/zombie combat, save create/reopen, name recovery and saved Join-button checks pass in Unity on isolated review data. Windows client build succeeded with zero errors and two existing grass warnings; packaged server startup/shutdown passed. Building/inventory regressions passed on sequential reruns; initial concurrent-build file-lock failures are recorded in phase 13. Manual/multiplayer acceptance remains separate.


### Mob animation sources - 2026-12-26

- Acquired four separate Meshy rigged FBX/texture bundles: wolf (5 clips), rabbit (5), goblin (6), zombie (7), at 10K triangles each. Balance unchanged; zero credits spent. Original five source models preserved.
- Verified bones, weighted meshes and 23 nonzero clip ranges by Blender import; recorded archives/checksums/manifest. Chicken and animal attack/hurt gaps remain. This is acquisition only: Unity/gameplay integration is pending. See phase 12 and the incoming README.


### World feedback and building plan � 2026-12-25

- [CHAR-08] Normalized first-person punches to the running reference and corrected tool orientation; retained actual skeleton poses.
- [ART-08, PLOT-01] Expanded the accepted outcrop to stone/ore resources and replaced berry spheres with leafy bushes. Added named plot boundary notices.
- [PLOT-03] Added editable B building menu and blueprint, snapping/rotation/previews/costs, eight parts, crafted doors and authoritative atomic persistence. Shaped stairs passed a real CharacterController ascent.
- [CHAR-08] Wildlife now wander/chase, recoil and flash when struck; removed redundant hit text. Fixed prescribed client respawn projection, with full defeat-loop acceptance still open.
- Fresh Windows build succeeded (zero errors, two existing grass shader deprecations); headless startup passed. Server, paid construction/save smoke, inventory regressions and scripted live punch/building/stair/wildlife/boundary checks pass. See phase 11 for exact evidence and remaining manual/multiplayer scope.


### Animation and mining pilot · 2026-12-25

- Exported a twelve-clip Meshy Humanoid donor through the existing web session without spending credits. Installed trimmed punch/sword actions and directional crouch; preserved calibrated idle, reverse movement and jump.
- Added editable native-rig axe work/melee and lower pickaxe arcs after rejecting the long charged axe preset for repeat gathering. Shared controllers select actions by held tool; native view arms follow the same poses.
- Replaced Stone node 4's sphere with a saved 90-triangle outcrop and matching collider, retaining ID/location/rewards/depletion. Added accepted-hit wood/stone chips and corrected self-capsule aim obstruction.
- Live variant/action, crouch/movement/arm, tree cut/chip and mining reward/depletion/repeat checks passed on the isolated review world. Console clean. Manual contact/feel, connected two-client action replication, broader node art and a new standalone build remain pending. See phase 10.

### World editing and visual development plan · 2026-12-25

- Grouped the saved playtest scene into six clear sections, preserving existing transforms, active states and serialized gameplay references. Labelled Order/Chaos anchors as reference markers.
- Added an editor-only World Editing Guide with selection shortcuts, clean scenery view and restoration of UI/editor helpers. Game-view UI remains active.
- Added practical world-editing instructions and a staged visual plan beginning with one convincing mining-rock interaction. Mining, new animation imports and blueprint construction remain proposed work.
- Verified unchanged transforms/references, live review connection, 36 inventory slots, 21 resource nodes, advancing frames and HUD rendering; Console clean. Left Unity stopped and saved. No new standalone build or paid asset requests.

### Backward locomotion, native arms and held tools · 2026-12-25

- Added reversed walk/run clips with aim-consistent backward diagonal facing, stair-contact grace, hips-over-feet idles and a revised authored punch/jump brace. Native first-person forearms share body poses with stable framing.
- Added editable temporary swords, axes, picks, bow, fishing rod and berries on native hand bones in first person/F5 and existing remote equipment presentation. Construction items are not wielded as tools; blueprint modular building/chests remain the next building pass.
- Removed rejected Meshy scene placements, retaining downloaded art for the user's decision. Seven pilot requests completed for 105 reported credits; no other generation submitted. Corrected material-resume/full-resolution import handling; 26 offline tool tests passed.
- Live Unity movement, all-variant arm/stance and ten-item checks passed; captures reviewed and native Console clean. No server changes or updated standalone build for this follow-up. See phase 8 checkpoint.

### Meshy Order/Chaos pilot preparation · 2026-12-25

- Added explicit image collections so Order/Chaos's 50 references become separate faction-prefixed assets while retaining multi-angle folders. Assigned moderate per-asset triangle targets and 2K/4K stylized PBR settings; full first-pass estimate is 750 credits.
- Restricted the default run to the user's seven pilot assets with a 105-credit estimated cap. Added subset selection/full preview controls and passed 25 offline tests. Generation remains blocked on the missing API key; no paid requests were submitted and no gameplay/Unity systems changed.

### Supplied skeletons, reputation and direct inventory dragging · 2026-12-25

- Integrated all three supplied Meshy humanoids with their textures and four movement clips, saved editable locomotion controllers/idle clips, F5 views and remote-player models. Removed species-selection UI/login handling.
- Replaced the temporary first-person hand with extracted arms from the supplied models. Added flickering head lights, tapered native flame particles and a short world-space smoke trail, with matching variant colors.
- Added server-owned murder appearance thresholds (blue 0–4, gray 5–9, permanent red once ten is reached), one-count-per-real-day offline decay, persisted timestamps/red latch and legacy-save migration. Atonement preserves murder reputation. Existing temporary criminal/guard rules remain separate.
- Normal inventory movement now uses one atomic drag-release transaction: move, merge, swap or right-drag half; outside release cancels. Plain clicks leave stacks in place. Shift/number shortcuts and restoration of older saved cursor stacks are retained.
- Added authenticated nearby registered-name lookup, editable depth-tested overhead nameplates with law colors, and murder counts in the HUD/backpack summary.
- Passed backend threshold/decay/reload/reset and direct-drag conservation tests, plus scripted live F5/movement/effect, three-client color/name authority and actual pointer-drag checks. Captures and final build outcome are in the latest checkpoint.

### Standalone Meshy art pipeline · 2026-12-25

- Added `tools/meshy/`: drop-folder single/multi-angle image processing, JSON face targets and stylized textures, official Meshy v2 generation requests, automatic FBX/map downloads and generated-only editable Unity URP material remaps.
- Added offline credit estimates, typed approval, cumulative estimated batch budget, concurrent task/rate limits, saved task IDs/progress, free resume, completed-asset skipping and safe handling of uncertain submissions. API keys stay in environment variables. No paid requests submitted and no gameplay/networking/scene changes.
- Passed 18 offline tests and a synthetic FBX/material import check in Unity. Actual Meshy generation and provider-output art review await explicit spending approval. See `tools/meshy/README.md`.

### Order feedback and game-feel pass · 2026-12-24

- Fixed world lettering drawing through scenery. ORDER plaques now sit on the exterior face of each supplied wall gate; lettering is depth-tested and back-face culled. Added opaque backings and raised the arcanist label above its doorway.

- Made environmental rocks and saved resource stones solid, added garden trunk colliders, and moved the magic-shop rock clusters clear of its staircase. Exported additional Order decoration collision for authoritative checks. Kept random wilderness props out of authored Order.

- Added 25,664 saved meadow tufts (three blades each), clear road margins, three full-size terrace trees, and an animated waterfall down the spiral centre. Saved patches, materials, trees and water remain editable in the hierarchy.

- Fixed direct item drags spreading across crossed slots; they now target the release slot and can swap with an occupied slot. Kept painting for carried stacks. Fixed inventory commands waiting behind a background read without being resumed.

- Replaced blocky chop marks with a bottom-screen server-state hit counter and removed per-hit tree recreation. Added a saved replaceable skeleton fist with a quick swing and settle. Increased authoritative fist/tool/sword ranges to 2.6/2.85/3.0m and bare-hand tree reach to 3.15m.

- Connected the existing public-chat protocol to the visible HUD: T opens chat, Enter sends, Esc closes, Up/Down recalls sent messages; history fades when closed and player text renders literally.

- Live checks passed for drag/swap/painting conservation, polling overlap, two registered chat clients, stone/trunk collision, hand animation and tree counter, welcome/bank/magic-shop access, and a punch beyond the old reach. Refreshed Windows build succeeded with zero errors; startup smoke passed. Two existing third-party grass-shader deprecation warnings remain.

### Order and playable-flow phase · 2026-12-24

- Produced a Windows player build with zero build errors and verified standalone startup without exception/error matches. Final UI polish fixes rounded sprite imports, partial/zero skill fills and page scroll reset. Two existing grass-shader deprecation warnings remain. Added an isolated-review launcher and persistent working instructions in AGENTS.md.

- Built a new authored Order from the user's supplied wall outline, with softened architecture, an open colonnaded bank and spiral gold emblem, timber welcome house and stairs, planted dual spiral garden, market stalls, accessible magic tower, houses, paths and a workbench. Saved Blender sources, the build script, Unity materials and an editable town prefab.

- Replaced the old Order district geometry in the playtest, including its obsolete collision checks. Generated quarter-metre server collision columns from the authored solids; matched server/client town ground, protected footprint and service positions. Fixed the saved player start to the welcome-house upper floor. Kept the original FBX and existing save files intact.

- Exposed the terrain material actually used at runtime. Applied non-pixel terrain materials and a warm daylight/ambient setup. Moved the western Briarback outside the new city and aligned four guard posts with corner entrances.

- Added visible smooth resource nodes outside Order, retaining resource indices and the timber positions used to generate stable tree IDs. Connected node visibility/collision to the existing server depletion mask.

- Added server-validated Shift transfer, hovered number-key swaps and counted cursor placements for left/right drag distribution. Preserved saved slots/cursor and packet shape. Fixed full matching stacks swapping their contents unexpectedly. Added conservation, capacity, invalid-action and reload checks.

- Rendered 39 smooth item icons and connected backpack/hotbar/cursor artwork. Added ten existing skill readouts, levels, progress, training hints and combat skill-lowering controls. Added missing weapon/tool/food/scroll/armor use actions and correct selected-tool arguments to server requests. Right click places supported building items; left click removes placed blocks.

- Added E interactions near authored service points, more recipes and merchant purchases, bank/purse balances and clearer action notices. Shops continue using banked gold under the existing rules. Hid species selection while the supplied single skeleton model is pending.

- Live checks passed in the isolated review world: inventory gestures and conservation; physical spawn/bank/magic-shop access; banking; crafting/equipping a pick; primary-use mining and depletion; buying/equipping a sword, defeating and looting a Briarback, contract reward and banking earnings. Controlled position setup was used between locations; the tested approaches used CharacterController movement. This was not a manual whole-world or multi-client playtest.

### Inventory phase 1 · 2026-12-24

- Added an editable Inventory Workspace prefab to Lostshard Playtest: 27 backpack slots, nine hotbar slots, side tabs and a right-hand extension for Crafting, Property, Clan, Services and Skills.

- Kept the backpack visible while using extension pages. Saved page controls and slot views in the prefab instead of rebuilding them during data refreshes.

- Connected the existing crafting, plot claim, clan, bank, travel, contract and skill actions/data. Added scrollbars, recipe quantities, carried-stack presentation, hover names, action feedback and I/Escape close behavior.

- Hid the duplicate gameplay HUD while the workspace is open. Queued inventory clicks during server requests so rapid stack interactions execute in order.

- Verified live in Unity against a separate review save: pointer-driven moves, splits and single placement; count conservation; all side tabs; real plank crafting cost/output; stable slot objects; service scrolling; cursor retention on reopen; rapid consecutive clicks; screen bounds. Final Console: zero errors and warnings. Server build passed.

- Phase boundary: item icons, Shift transfers, number-key swaps, drag distribution and container UI remain pending. Skeleton conversion and Order FBX integration have not started. See [the phase checkpoint](docs/IMPLEMENTATION-PHASES.md).

### Unity playtest · 2026-12-18

- Replaced the assigned action bar with a server-saved 27-slot backpack, nine hotbar slots and a saved cursor. Added stack pickup, half-stack pickup, single-item placement, merging, swapping and item drops.

- Displayed server drop pouches in Unity and added nearby E recovery.

- Checked the slot capacity during all saved item awards so new resources cannot silently exceed the visible inventory.

- Kept gold as the existing separate purse balance while migrating carried items and tools into slots.

- Restored one Chaos skull entrance model after the textured prefab and district skull overlapped; kept animated eye lava.

- Spread Order's authored layout to 1.68× width and 1.58× depth, with matching terrain and regenerated district data.

- Exported the matching server forest layout alongside districts so new town space does not retain stale Unity tree positions.

- Added all carried resource and crafted item counts to the backpack, plus owned tools, usable hotbar assignments, and axe/pick crafting actions.

- Matched visible tree size and trunk collision to the server forest, added damage marks for each chop, and retained the felled stump and collection stages.

- Mirrored the raised blue Order gate letters and the gold bank symbol in the Unity export.

- Expanded the hotbar to eight assignable slots with live inventory counts and per-character slot preferences.

- Added a visible hunt objective and direction to the Chaos skull entrance.

### Unity playtest · 2026-12-17

- Added a basalt surface fortress, halls and animated lava streams around the Chaos skull approach. Flattened the fortress interior in shared terrain rules.

- Exported drawn sign textures with corrected horizontal UVs.

- Added server wildlife presentation, practice and collection input, a skills ledger and additional service actions.

- Matched imported character height to the player controller.

- Added [the Unity development plan](UNITY-DEVELOPMENT-PLAN.md) with verification steps and remaining milestones.

## Playtest-2026-12-13_15-14-10.917

- `+` The first Briarback hunt marker guides new players through Order's North Gate on the way out and back. The map keeps showing the final destination. [LOOP-03]

## Playtest-2026-12-13_15-10-42.953

- `+` The Willowbank cottage now has a stone base, arched attic panel, and curved timber fascia on the road-facing gable. [ART-05] [ART-08]

## Playtest-2026-12-13_15-07-58.428

- `+` Added clusters of wildflowers along the Willowbank road shoulders. The cleared path stays readable, and excavation removes the plants with the rest of the terrain dressing. [ART-05] [ART-07]

## Playtest-2026-12-13_15-04-46.661

- `+` Torn cloth standards with faded sun emblems mark the playable ruin arches. They dress the entrance pillars while leaving the arch open. [ART-04] [ART-05]

## Playtest-2026-12-13_15-02-10.592

- `+` Restored legacy spell names and incantations for the implemented Fireball, Heal Self, Light, Screech, Teleport, Mark, Recall, and Gate Travel equivalents. Chat and bound sticks use the same spell rules, including numbered mark slots. [MAGIC-01] [MAGIC-02]

## Playtest-2026-12-13_14-58-45.254

- `~` Grounded trunks, stumps, and roots into the hillside. Root segments now follow the local ground instead of bridging across the slopes. [ART-06] [HUB-05]

## Playtest-2026-12-13_14-55-42.495

- `+` Stands of harvestable trees frame both ridges above the Skull Gate. Existing tree IDs are preserved, and the Chaos capture checks that the new trunks have collision and leave both stairways clear. [ART-06] [HUB-05]

## Playtest-2026-12-13_14-53-00.299

- `+` A cratered moon appears beyond the terrain at night and disappears underground and in daylight. The Skull Gate capture checks both sky states. [ART-11] [HUB-05]

## Playtest-2026-12-13_14-50-36.483

- `+` Steep cliffs around the Skull Gate show weathered stone beds and dark grooves. Ground texture tests now cover the adjoining Chaos ridge chunks as well as the meadows. [ART-07] [HUB-05]

## Playtest-2026-12-13_14-46-43.442

- `~` The Moon Jump playtest shows the jump height from a clear meadow viewpoint. [MAGIC-02]

## Playtest-2026-12-13_14-45-34.253

- `+` Moon Jump lets players at Magery 20 jump higher for ten seconds. Cast with chat or a bound stick for 20 mana, one feather, and one rune dust. It has a two-second cooldown. [MAGIC-01] [MAGIC-02]

## Playtest-2026-12-13_14-40-39.830

- `~` Shortened the Flame Skull tongues and ember trails and reduced the baked flame opacity so the flame stays closer to the skull. [CHAR-02]

## Playtest-2026-12-13_14-39-47.792

- `~` Flame Skull has independently flickering translucent tongues above the skull and small rising embers. Both local and remote players show the fire. The local model casts a small warm light. [CHAR-02]

## Playtest-2026-12-13_14-36-47.439

- `~` Ghost bodies are more translucent and have a soft pale-blue glow while their dark sockets stay readable. The same finish appears on local and remote players, in character creation, and on Ghost NPCs. [CHAR-04] [CHAR-05]

## Playtest-2026-12-13_14-34-03.495

- `+` From Mining level 50, stone outcrops yield placeable Willow stone alongside raw stone. Level 100 yields two building blocks. The Mining panel and outcrop cue show the perk. [LOOP-08]

## Playtest-2026-12-13_14-30-23.855

- `~` Moved the excavation check into clear ground beside the original stump for a clean view of the rock surface. [LOOP-07]

## Playtest-2026-12-13_14-29-11.363

- `~` The excavation capture shows the early and advanced crack patterns with a clear view of the struck surface. [LOOP-07]

## Playtest-2026-12-13_14-28-00.753

- `+` Breaking blocks and excavating terrain now show cracks that spread after accepted strikes. The server reports progress for the equipped tool, and the effect clears when the block breaks. Multiplayer requires this build's matching server. [LOOP-07] [PLOT-01]

## Playtest-2026-12-13_14-24-01.916

- `~` Distant terrain reuses a coarse world-aligned height grid for shading, with full edge vertices for the detailed terrain transition. The streaming check compares neighboring heights and normals, including at the world border. [WORLD-05] [WORLD-09]

## Playtest-2026-12-13_14-21-45.192

- `~` The distant-terrain cache keeps recently used horizon meshes so a return trip can reuse them alongside nearby chunks. [WORLD-06] [WORLD-09]

## Playtest-2026-12-13_14-20-55.047

- `~` Leaving an area cancels unneeded terrain jobs. The client adds at most two detailed chunks per update, fills the view with distant terrain while waiting, and favors retaining the area a player just left. [WORLD-06] [WORLD-09]

## Playtest-2026-12-13_10-12-07.751

- `+` Player-built planks have wood grain and board seams. Stone and terracotta have textured joints, and doors and chests have wood grain. The first shelter reopens with the new material treatment on existing blocks. [ART-08] [PLOT-01]

## Playtest-2026-12-13_10-09-18.373

- `~` The named solo playtest captures the completed shelter from outside after reopening and walking inside it. [LOOP-03]

## Playtest-2026-12-13_10-07-36.131

- `~` The first-shelter playtest now uses a fresh named character and the real Play Solo button. It checks blank-name rejection, species selection, the lawful empty start, the Welcome Hall exit, and name persistence alongside the first hunt and shelter. [LOOP-03] [UI-01]

## Playtest-2026-12-13_10-04-30.089

- `+` Aiming at a nearby visible player shows their alignment before combat. The server also sends hit and defeat cues so opponents flinch and fall at the encounter. Multiplayer uses the matching client and server in this build. [CHAR-08] [CHAR-09] [LAW-01]

## Playtest-2026-12-13_10-01-18.800

- `~` The armor playtest now checks incoming damage with the normal first-person camera after inspecting the equipped character in third person. [CHAR-08]

## Playtest-2026-12-13_10-00-42.190

- `+` Incoming hits briefly roll the first-person camera or flinch the local third-person character. Defeated creatures tumble before the loot pile settles at their server position. [CHAR-08] [LAW-03]

## Playtest-2026-12-13_09-58-01.735

- `~` The Chaos audit captures the route markers from above the floor and opens the matching map at the cavern bank. [HUB-04]

## Playtest-2026-12-13_09-57-39.776

- `+` Chaos has gold floor chevrons to the Skull Gate and violet chevrons to the Back Passage, with matching routes on the map. The underworld playtest walks both paths, both stairways, and the forge and shrine approaches. [HUB-04]

## Playtest-2026-12-13_09-54-43.468

- `~` Moved the vista cameras into a gap in the existing woodland along the meadow trail. [ART-12]

## Playtest-2026-12-13_09-53-41.897

- `~` The vista pass adds a wider forest-edge viewpoint and leaves space for the complete player silhouettes in the foreground. [ART-12]

## Playtest-2026-12-13_09-52-29.470

- `~` The reference capture now looks north from the Willowbank meadow trail at character height. [ART-12]

## Playtest-2026-12-13_09-51-30.890

- `+` The Willowbank approach has a weathered crossing arch with ivy and banners, and the cottage's trail-facing walls have timber framing. Added a playable vista capture with the four current species models. [ART-05] [ART-08] [ART-12]

## Playtest-2026-12-13_09-48-05.272

- `~` F5 melee now starts at the shoulder, bends at the elbow, and follows through forward and down with a torso turn. The local and remote player rigs use the same strike poses. [CHAR-07]

## Playtest-2026-12-13_09-40-31.005

- `~` Assaulting a lawful clanmate follows the standard crime rules. Only killing a lawful target adds a murder. Temporary criminal flags retain their expiration across a restart, including time spent offline. [LAW-01] [LAW-02]

## Playtest-2026-12-13_09-37-01.975

- `~` The night capture checks the cottage lantern from within its light radius and keeps the wider daylight view for comparison. [ART-09]

## Playtest-2026-12-13_09-36-02.947

- `~` Closed the curved roof's underside with a timber soffit and framed the whole cottage in the in-game comparison capture. [ART-05] [ART-08]

## Playtest-2026-12-13_09-35-10.630

- `+` Willowbank's foreground now has a curved terracotta roof with a shaped timber edge and planted beds flanking the cottage door. Roof collision follows the curve. The beds sit on protected ground and leave the entrance open. [ART-05] [ART-08]

## Playtest-2026-12-13_09-31-32.784

- `+` Nearby player loot piles display together. Recovering one removes its own model, and the smoke test checks a new death pile alongside an older saved pile before and after a restart. Multiplayer requires the matching client and server from this build. Existing saves keep their paths. [LAW-04]

## Playtest-2026-12-13_09-28-05.864

- `~` Rivers now show softer silt-colored edges, moving shallows, and wave-shaped highlights. The visual surface stays aligned with the swim level, with matching shoreline and wave normals across chunk edges. [ART-10]

## Playtest-2026-12-13_09-25-50.784

- `~` The private-server smoke test approaches the Order reagent merchant from the customer side of the counter. [HUB-03]

## Playtest-2026-12-13_09-24-50.051

- `~` The private-server smoke test visits customer-side bank positions with clear footing in both towns. [HUB-03]

## Playtest-2026-12-13_09-22-48.759

- `~` Remote strides follow interpolated travel distance. Verified the four playable species through walking, sprinting, crouching, jumping, landing and swimming in the client. [CHAR-06]

## Playtest-2026-12-13_09-21-05.454

- `~` Character steps now plant through the stance phase, follow the travel direction, and lift into the next step. Added distinct jump, landing and swim motion. [CHAR-06]

## Playtest-2026-12-13_05-00-17.130

- `~` Verified that felling removes the canopy shadow and that the first hunt and shelter remain playable. [ART-06] [LOOP-04]

## Playtest-2026-12-13_04-57-21.077

- `+` Nearby woodland has bark grain, canopy flecks and soft shadows that conform to the terrain. Felling removes the canopy shadow, and excavation clears shadows from the hole. [ART-06] [ART-09]

## Playtest-2026-12-13_04-53-30.631

- `+` The world map and terrain show an overland route from the Willowbank approach to a Chaos entrance. [HUB-07] [WORLD-04]

## Playtest-2026-12-13_04-50-53.525

- `+` A lit public crossing links the Willowbank road approach and Chaos. The map marks both stone portals. The Order landing is exposed to guard calls, and players can still use the town roads and Chaos exits. [HUB-07] [LAW-02] [ART-11]

## Playtest-2026-12-13_04-44-36.729

- `~` Terrain edits reuse the blended chunk materials, including along chunk borders. [WORLD-05] [ART-07]

## Playtest-2026-12-13_04-43-10.647

- `~` Ground materials blend between grass, trail dirt, river silt and Chaos ash with shadows and grain sampled across chunk borders. [ART-07] [ART-09] [WORLD-05]

## Playtest-2026-12-13_04-37-51.935

- `+` The walls, roofs and elevated garden of Order remain visible from the wilderness when only distant terrain is loaded. Nearby chunks replace the silhouettes with the playable buildings. [ART-05] [WORLD-06]

## Playtest-2026-12-13_04-35-40.570

- Rebuilt the existing game.

## Playtest-2026-12-13_04-32-14.720

- `~` The player can step onto low built floors at a doorway without snagging on the slab edge. [PLOT-01] [LOOP-04]

- `~` Verified an empty-profile hunt pays for a floor, walls, roof and door, and that the player can reopen and enter the saved shelter. [LOOP-03] [LOOP-04]

## Playtest-2026-12-13_04-30-37.523

- Rebuilt the existing game.

## Playtest-2026-12-13_04-29-10.516

- `~` The first-claim guide checks the plot footprint against protected sites and other claims before showing the claim prompt. [LOOP-03] [PLOT-01]

## Playtest-2026-12-13_04-26-44.853

- `~` The first-shelter playtest chooses a flat lot before building and reopening the claimed structure. [LOOP-04]

## Playtest-2026-12-13_04-25-02.797

- `+` Chuck and Marvin sell a one-time first shelter bundle with 68 planks and one door for 13 carried gold. A successful starter hunt funds a small shelter. [LOOP-03] [LOOP-04] [LOOP-06]

## Playtest-2026-12-13_04-20-52.023

- `~` Willowbank has a walkable arched entrance with matching collision, a glazed attic window and a lantern over the arch. [ART-05] [ART-08]

## Playtest-2026-12-13_04-18-23.175

- `+` Seeded ruins offer guarded relics on stone altars. Defeat the guardian and recover the relic for carried gold. Each character can recover each site once per world. [LOOP-05] [HUB-06]

## Playtest-2026-12-13_01-21-21.759

- `~` Verified Marvin sells planks, stone and glass at the listed carried-gold prices and rejects purchases without enough gold. [LOOP-06]

## Playtest-2026-12-13_01-18-52.231

- `~` The starter guide follows the Briarback hunt from waypoint through recovery and the first land claim. Existing player waypoints stay selected. [LOOP-03]

## Playtest-2026-12-13_01-17-00.931

- `+` The Willowbank lantern lights the cottage and its approach at night. The cottage casts a soft baked shadow into the meadow. [ART-09]

## Playtest-2026-12-13_01-14-51.663

- `~` Player drops tumble into piles of the dropped item categories. Verified that a second player can recover gold and materials after a server restart and cannot recover them twice. [LAW-04]

## Playtest-2026-12-13_01-13-50.515

- `~` Player drops tumble into compact piles with pieces that reflect the actual categories of dropped belongings. [LAW-04]

## Playtest-2026-12-13_01-10-30.778

- `~` Meadows now grow in patches with bent blades and small petaled flowers. Growth thins on Chaos ash and stays clear of seeded trails and excavated ground. [ART-07]

## Playtest-2026-12-13_01-08-51.134

- Rebuilt the existing game.

## Playtest-2026-12-13_01-08-18.972

- `~` Refined the cottage window glazing and verified the entrance with the normal player movement controller. [ART-05] [ART-08]

## Playtest-2026-12-13_01-07-06.988

- `~` Willowbank cottage has a carved oak entrance, stone courses, warm windows, flowers and a lantern in the playable world. [ART-05] [ART-08]

## Playtest-2026-12-13_01-02-55.321

- `+` Chuck in Order and Marvin in Chaos sell building stone and glass alongside planks. Glass blocks are solid and render as translucent windows. [LOOP-06]

## Playtest-2026-12-13_00-58-11.521

- `~` Broadleaf trees now vary in height and crown shape, with flared roots and curved branch forks nearby. [ART-06]

## Playtest-2026-12-13_00-56-13.894

- `+` Added the detailed handoff checklist and linked its completed items to build notes. [SHIP-03]

## Playtest-2026-12-13_00-53-36.230

- `+` Seeded ruins have ivy-covered masonry arches with walkable openings and solid stone overhead. [ART-04]

## Playtest-2026-12-13_00-50-51.548

- `~` Play Solo generates a seeded world on a fresh profile. Existing worlds reopen with their saved layout.

## Playtest-2026-12-13_00-50-19.631

- `+` The game now ships with a changelog, including changes since the previous build. [SHIP-02]

## December 13, 2026 · Creature loot · 2e60f38

- `+` Creature loot appears as a small pile of individual items, with a brief tumble and ground shadows. [LOOP-02]

- `-` Removed the generic sack model for creature drops.

## December 12, 2026 · Wilderness trails · 56c106e

- `+` Dirt trails connect seeded ruins to existing routes near Order and Chaos. They appear on the world map. [WORLD-02]

- `~` Added ivy and filled the gaps in ruin masonry.

## December 12, 2026 · Seeded ruins · d85db29

- `+` New worlds save a seed and generate ruin sites and regional wildlife. Ruins have map waypoints, solid walls, and claim protection. [WORLD-01]

- `~` Updated the network protocol to send the generation settings. Earlier saves without a seed retain their original layout.

## December 12, 2026 · Order hunt contract · 70292b9

- `+` Chuck offers a repeatable Briarback contract. Recover the loot and return to him for payment. [LOOP-01]

- `+` Chuck and Marvin sell bundles of planks for carried gold.

## December 12, 2026 · Chaos highlands · e316855

- `+` Added basalt ridges, conifers, and scorched trees near Chaos. [ART-03] [HUB-05]

- `~` The ground and daylight shift toward an ash and violet palette around the skull.

## December 12, 2026 · Chaos skull and lava · 3067e62

- `~` Rounded the skull's stone surface around the existing staircase and entrance.

- `+` Animated both lava falls and added warm light near the sockets.

- `-` Removed the stepped exterior mesh and static lava bands.

## December 12, 2026 · Distant terrain and sky · 85ed820

- `+` Distant terrain fills the view beyond the active detailed chunks. [ART-02]

- `~` Replaced the solid cloud meshes with soft-edged cloud layers.

## December 12, 2026 · Materials and species effects · a709775

- `+` Added trail and meadow textures, masonry detail, and local lighting from Flame Skull. [ART-01] [CHAR-02]

- `~` The playable client shows translucent Ghost and Flame Skull effects in character selection and third person.

## December 12, 2026 · Playable build package · 8ce9ee8

- `+` Added the design handoff and reference images.

- `~` Added branching trees, meadow detail, warmer daylight, and layered roof tiles. [ART-06] [ART-08]

- `+` The published package includes the solo server. [SHIP-01]

## December 12, 2026 · Playable launch and death drops · 1d009cd

- `~` A normal launch opens the full game menu, including inventory and spells. The limited exploration scene is available explicitly.

- `+` The expedition scene saves recoverable player death piles containing carried gold, building supplies, and the equipped sword.

