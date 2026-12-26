# Lostshard - Conflict completion checklist

The design authority is `docs/LOSTSHARD-CONFLICT-HANDOFF.md`. Its supplied images govern the visual target. This checklist tracks implementation and verification. [Build history](CHANGELOG.md) records what actually ships.

- **Checked** means the named behavior is implemented and was observed in the playable game or covered by a check that exercises that behavior. Broader requirements can still be open.
- **Open** includes partial work. If a release changes part of an open item, record the same ID in the changelog and leave the box open.
- Put the IDs of completed or changed items in the corresponding `Unreleased` bullets, such as `[ART-04]`. Publish files those bullets under a build ID and validates the checklist references.

## Current feedback checkpoint (phase 13)

- [x] Connect the four acquired Meshy rigs and a temporary chicken to server-driven movement, attacks, hurt, death and loot removal.
- [x] Saved cover with Singleplayer/create/reopen, Multiplayer Join, remembered display name, canonical-name recovery and title return.
- [x] Isolated-world scripted rig, live combat, menu lifecycle and regression checks; matching Windows client/server build.
- [ ] Manual skin/contact/gait acceptance, two-client checks, full defeat/respawn loop and Steam identity/lobbies.

## Earlier feedback checkpoint (phase 11)

- [x] Running-reference first-person punch consistency and corrected tool orientation; manual feel remains open.
- [x] Expand accepted stone/ore art and replace berry spheres with saved bushes.
- [x] Named protected-area entry/exit notices; network claim renaming remains open.
- [x] Prototype snapped building plan, eight pieces, atomic costs/persistence and walkable shaped stairs.
- [x] Moving/chasing wildlife and hit recoil/flash without redundant hit text.
- [ ] Full defeat/respawn loop, two-client action replication, richer construction art/stability and user acceptance. Broad PLOT-03/CHAR-08 remain open.

## Art, lighting, and camera

- [x] [ART-01] Render nearby terrain and landmark masonry with world-space materials.
- [x] [ART-02] Draw distant ridges and soft clouds in the playable world.
- [x] [ART-03] Rework Chaos's skull, dual lava falls, and surrounding highlands while preserving access.
- [x] [ART-04] Give seeded ruins an ivy-covered stone arch with a walkable opening and solid arch ring.
- [ ] [ART-05] Recreate the playable composition of the primary reference. Include the cottage and garden in the foreground, winding trail, trees, ruins in the middle distance, and Order's wall and spiral ring on the skyline. Willowbank has a curved tiled roof and planted beds beside its arched entrance. The walk-through checks roof and garden collision, the entrance, and the lantern at night. The distant Order skyline switches to the full town as nearby chunks load. The seeded ruin arches have weathered standards with painted sun emblems. The linked vista and final composition remain open.
- [ ] [ART-06] Replace visibly procedural tree shapes with natural branch silhouettes, layered canopy masses, varied species and sizes, and near/far detail models. The nearby canopy and bark materials render in the playable client. The harvest check proves a felled canopy stops casting its standing shadow. Trunk bases and roots follow the rendered slope, including the distant trunks and stumps. Final silhouettes, LOD transitions and the full collision audit remain open.
- [ ] [ART-07] Improve grass, flowers, moss, cliffs, fallen logs, terrain transitions, and trail edges. Verify that chunks and material seams disappear in motion. Grass clusters and petaled flowers are in the normal terrain chunks. The Willowbank road has a denser flower verge along its shoulders that keeps the path and garden clear. Grass, dirt, ash and silt now blend between cells. Texture borders match in the two-seed check. Exposed Chaos ridges have alternating rock beds and grooves. Additional cliff shapes, fallen logs and the full in-motion seam review remain open.
- [ ] [ART-08] Give architecture shaped timber, slate or ceramic tiles, beveled stone, glass, lanterns and coherent interior/exterior material scale. Willowbank and seeded ruins now use tiled material finishes in the playable client. Willowbank's road-facing gable has a stone plinth, timber fascia, and an arched attic panel. Check both hubs against the references.
  - Player-built planks, stone, terracotta, doors, and chests use textured materials. The shelter check verifies the material and texture coordinates after the world reopens. Shaped build pieces and broader material comparisons remain open.
- [ ] [ART-09] Refine directional shadows, ambient lighting, contact shadows, distance haze, exposure, sky gradients, and day/night transitions. Verify the result in movement and rain or fog if present. Willowbank has directional ground shading and a checked night lantern. Wider lighting and weather review remain open.
- [ ] [ART-10] Refine water, rivers, waterfalls, shoreline transitions, and reflections or approximations. Keep swimming, bridges and surface collision consistent.
  - The playable river has silt-colored shallows, animated bank ripples, and world-space normals for specular highlights. The swim check covers two chunk edges meeting at the same water level, both bank crossings, and the bridge deck. Waterfalls and a wider lighting review remain open.
- [ ] [ART-11] Match the companion concept's warm Order approach and cooler Chaos approach with identifiable silhouettes in both daylight and moonlight. A cratered night moon now renders in the playable sky. Verify the reference composition and the wider Chaos forest independently.
- [ ] [ART-12] Define side-by-side comparison shots from actual client gameplay. Review foreground materials, midground landmarks, skyline composition, all four species, and movement against the reference before calling visual fidelity complete.
  - The Willowbank vista capture uses the playable terrain, cottage, crossing and player rigs at four meadow viewpoints. Continue refining the sightline, lighting, and visual match against both references.

## Species and animation

- [ ] [CHAR-01] Match the Ragdoll reference at full size and during play, including silhouette, button eyes, stitching, cloth grain and patches.
- [ ] [CHAR-02] Match the lighter Flame Skull proportions, skull curvature, eye sockets and ribcage. Finalize small, partly transparent flames and embers in both lighting conditions.
  - Local and remote players share animated translucent flame tongues and compact embers. The local character's flames cast a small warm light. The capture checks both player views in daylight and at night. The overall mesh proportions and final fire fidelity remain open.
- [ ] [CHAR-03] Match the Lizard's rounded snout, belly plates, spots, claws, and curved tail. Verify profile and rear views as well as the face.
- [ ] [CHAR-04] Refine the current skull-like Ghost with readable translucence, clean rim lighting, and a stable curled silhouette on bright and dark ground.
  - Local, remote, creator and town variants use the same spectral finish on imported Ghost meshes. The client capture checks translucent body texels and opaque face marks for both player views and records daylight and darkness. Final silhouette and rim fidelity remain open.
- [ ] [CHAR-05] Audit all four mesh/texture variants for seams, UV performance, lighting, and the same gameplay reach and hitbox.
- [ ] [CHAR-06] Check the full idle, walk, sprint, jump, crouch, swim and landing set for each species. Prevent foot sliding, floating feet or limb distortion on slopes.
  - The client tour exercises walk, sprint, crouch, jump, landing, and swim across all four species. Local steps sample support height and remote steps follow interpolated travel distance. Final slope, deformation, and multiplayer visual review remain open.
- [ ] [CHAR-07] Give swings, casts, chopping, mining and gathering distinct startup, impact and recovery frames in first and third person.
  - Third-person melee has a shoulder-led forward and downward arc, an elbow bend, and a torso turn. The first-person hand path has its own capture. Movement during a strike, tool-specific actions, casting and multiplayer visual review remain open.
- [ ] [CHAR-08] Add clear hit reaction, knockback and defeat motions for players and creatures.
  - Creature hits show a jolt and impact shards, with a short collapse before the loot mesh. Incoming hits roll the first-person view around its aim axis and flinch the local third-person rig. Remote players react to confirmed hits and fall where they were defeated. Knockback and multiplayer edge cases remain open.
- [ ] [CHAR-09] Add subtle lawful, criminal and murderer expression variants. Verify identification relies on alignment cues.
  - The client displays a color-coded Lawful, Criminal or Murderer label when aiming at a nearby visible player. Server changes are replicated. Species expression variants remain open.
- [ ] [CHAR-10] Check player-scale NPC silhouettes, iron guard protection and visual profession markers and titles for guards, vendors and bankers.

## Hubs and authored locations

- [ ] [HUB-01] Audit Order's four compass exits, signs, tall outer perimeter, approach paths, guard posts, banking access and market stalls.
- [ ] [HUB-02] Walk both stairways of Order's spiral in both directions. Check every pier, upper garden route, tree, and descent for collision and headroom.
- [ ] [HUB-03] Verify the bank faces the plaza and has the intended interior, services, and clear approach. Verify the Welcome Hall and spawn tutorial route.
- [ ] [HUB-04] Audit Chaos's connected cavern, both exits, skull stair, vendors, banker, forge, shrine and cake tree. Test all support and collision transitions on foot and after teleport.
  - Both exit paths have distinct floor chevrons and matching map lines. The underworld capture follows each from spawn, checks both physical stairs and passage arrivals, and checks the routes to both merchants, the bank and the shrine. A complete cake-tree approach and all spell teleport landings remain open.
- [ ] [HUB-05] Dress the authored Chaos approach with detailed cliff strata, conifer forest, lighting transitions, rocks, and strong navigation cues. Steep ash slopes at the Skull Gate have exposed strata. The surface night sky now includes a moon. The western and eastern ridges have new stands of harvestable trees outside the stair corridors. The larger forest composition and approach lighting still need work.
- [ ] [HUB-06] Add and test the seeded world's small remote settlements and distinct ruin and hunt types. Place landmarks around reliable paths and trade routes.
- [x] [HUB-07] The public crossing links the Willowbank approach and Chaos in both directions. The playtest verified protected landings, the warning and guard call on a wanted arrival, and an overland walk to a Chaos entrance.

## World generation and performance

- [x] [WORLD-01] Persist and transmit the world seed and generator version. Two seeds produce different ruin and wildlife layouts. Old saves reopen.
- [x] [WORLD-02] Connect seeded ruins to existing roads with map-visible trails. Run physical traversal checks on contrasting seeds.
- [ ] [WORLD-03] Generate large bounded geography per seed, including biome, river, ridge, and elevation planning. Keep authored hub footprints and exits intact.
- [ ] [WORLD-04] Generate reliable road crossings, bridges, wilderness alternatives, remote village placement and varied premium reward locations. The shared overland route from Willowbank reaches a Chaos entrance on foot. Validate the broader route network across a representative seed batch.
- [ ] [WORLD-05] Keep chunk edges seamless for terrain height, rendering, collision, excavation and player construction. Blended ground samples match along tested north and west chunk edges, and the excavation regression passed. Cover the full corner edit and same-world reload matrix.
- [ ] [WORLD-06] Stream and prefetch critical near terrain first, with cheaper midrange and horizon detail. Cancel stale work and cap frame uploads.
  - Terrain workers cancel when their chunks leave view and the client attaches at most two ready chunks per update. A travel test checks cold loads and returning to a cached meadow chunk. Prefetching before portals and further midrange work remain open.
- [ ] [WORLD-07] Persist original and new world edits, claims, deposits, NPC stocks and drops across restart and migration. Verify older saves load on a matching new build.
- [ ] [WORLD-08] Limit simulation and replication to the active areas and events for each player. Verify two or more people travelling far apart and meeting again.
- [ ] [WORLD-09] Profile frame times, memory, networking and server tick time on cold and warm travel, combat, excavation, and teleport. Tune budgets from recorded results.
  - The CPU streaming check records cold neighborhood readiness, a cached return, and the worst terrain update. Distant tiles reuse a coarse height grid for shading and normals. The check compares shared height and normals in the meadow and at the world border. Full frame-time and server profiles remain open.
- [ ] [WORLD-10] Evaluate the production renderer for visual fidelity, shadows, instancing, animation cost and stable frame pacing. Keep the same gameplay and tools during renderer integration.

## Survival, economy and first-hour loop

- [x] [LOOP-01] Accept, fight, recover loot and turn in the repeatable Briarback contract in the normal client. Buy planks and place one on a claim. Verify contract persistence.
- [x] [LOOP-02] Render distinct compact creature loot piles in the normal client and verify that picking them up satisfies the contract.
- [ ] [LOOP-03] Run a clean named account through species selection, Order welcome, empty inventory, first encounter, gold, a basic home and saved reopen without operator help or fixtures. The first-shelter test starts at the title screen in a fresh generated solo world. It verifies name entry, species, lawful spawn, empty inventory, and the walk out of the Welcome Hall before the existing hunt, purchase, construction and restart checks. The hunt guidance now leads through North Gate and resumes the destination after the gate in each direction. Walking the full route between all stops remains open.
- [x] [LOOP-04] A starter hunt pays for a small shelter without mining. The test began empty, crafted a wooden sword, bought 68 planks and a door with earned gold, then placed the floor, walls, roof and working door.
- [ ] [LOOP-05] Expand hunts, ruins, bounties and milestone contracts with readable difficulty, loot and repeatability. Include optional rewards for exploring farther out. Seeded ruin relics pay once per character per world. The playtest checked range, guardian lock, combat, payout and duplicate rejection after reopening. Encounter variety and the wider reward audit remain open.
- [ ] [LOOP-06] Sell common materials, including stone and glass, through both hubs and add themed finishes with balanced prices. Common stock is implemented in both towns. The Order hunt check verified buying all three bundles and placing glass. The Chaos market check verified all three prices and the insufficient-gold response. Both suppliers offer the one-time shelter bundle. Order purchase and duplicate denial passed. Themed stock and wider price balance remain open.
- [ ] [LOOP-07] Complete the resource loop for chopping, surface veins, quarrying, cooking and fishing. Validate tool tiers, timed cuts, visible yields, and recharge rules.
  - Block and terrain strikes now show progressive cracking from the server's break progress. The excavation capture checks two visible stages and verifies that the effect clears on completion. The broader resource and drop presentation audit remains open.
- [ ] [LOOP-08] Give higher Mining skill useful specialty materials for builders and smiths. Benchmark prices and repeat income against adventuring.
  - Surface stone outcrops yield placeable Willow stone at Mining 50, rising to two blocks at 100. The client identifies the outcrop and reports the building yield. The quarry playtest checks progress, yield, persistence, and placement. Distinct stone varieties and smithing inclusions remain open.
- [ ] [LOOP-09] Audit the item roster, loot tables and shop stock. Fit meaningful progression into gear upgrades, food and reagents, material purchases, and player trade.
- [ ] [LOOP-10] Test offline plot vendors, stacked sales, item swaps, armor, and persistent payouts between player profiles.

## Law, loss, combat, plots and clans

- [ ] [LAW-01] Verify every player starts lawful. Cover lawful self-defense, temporary criminal status, murders, persistent outlaw status, and atonement.
  - The justice playtest covers a new lawful player, the flag for assaulting a lawful clanmate, a lawful counterattack, timed flags after restart, persistent murders, and the Chaos shrine. A full progression through five actual kills and contested-defense edge cases remains open.
- [ ] [LAW-02] Review assisted kills, witnesses, flag expiration, guard calls, and safe entry into Order with multiple connected players.
- [ ] [LAW-03] Verify PvE and PvP attack timing, spell interruption, stamina, ranged hits and safe footing. Test first and third person.
- [ ] [LAW-04] Show player death possessions as compact visible world piles. Keep loot gained, secured assets, private and public pickup, repeated deaths and restart consistent. Nearby piles display together and survive a restart. The recovery test checks that another pile remains visible after pickup and that the recovered pile cannot be picked up again. Full inventory loss, access rules and hazardous terrain remain open.
- [ ] [LAW-05] Check all common and rare creature drops, including scrolls and competing claimants. Verify pickup, despawn, partial capacity and no duplication.
- [ ] [PLOT-01] Verify building on unclaimed land and on owned or entrusted plots. Include doors, locks, chests, claim boundaries and plot expansion.
- [ ] [PLOT-02] Validate base intrusion through openings, previously placed valid marks, and invited access. Include ambushes, retrieval and mark removal.
- [ ] [PLOT-03] Add and test the construction shape catalog covering walls, arches, roofs, slopes, windows and frames. Keep placement and collision usable.
- [ ] [CLAN-01] Verify mixed alignment membership, clan chat, permissions, headquarters, and clan travel.
- [ ] [CLAN-02] Verify three consecutive hill claims, claimant handoff between completed rounds, rival takeover, interruption, and reconnect.
- [ ] [CLAN-03] Add and verify contested creature event pickup and delivery with interception and bounded rewards.

## Skills and magic

- [ ] [SKILL-01] Verify all ten original skill families in normal play. Cover per-skill progress, shared cap, lowering, balance and effects.
- [ ] [SKILL-02] Verify Survivalism tracks recent local traces with appropriate range, age, clues and privacy.
- [ ] [SKILL-03] Complete Blacksmithy, Fishing, Taming and Lumberjacking mechanical parity using the original source audit.
- [ ] [MAGIC-01] Audit every legacy spell and alias from the handoff against its original implementation. Record effect, tier, target, timing, costs, fizzle, cooldown and slot behavior. The implemented Fireball, Heal Self, Light, Screech, Teleport, Mark, Recall, and Gate Travel equivalents accept their original aliases. The remaining effects and parity checks are tracked in the handoff.
  - Moon Jump is playable with the audited aliases, Magery requirement, mana, timing, and duration. Its Conflict reagent mapping and remaining parity differences are recorded in the spell migration table.
- [ ] [MAGIC-02] Verify that chat casting and stick binding resolve the same rules. Test saved bindings and learned scrolls in a real client.
- [ ] [MAGIC-03] Verify open-air directional Teleport, destination clipping, safe arrivals, interrupted Recall, Gate eligibility, and clan travel.
- [ ] [MAGIC-04] Verify all reagent paths, including gathering, drops, shops, home production and intermediate trades.

## Interface, verification and delivery

- [x] [SHIP-01] Bundle the authoritative solo server beside the Windows client. Verify the published solo build.
- [x] [SHIP-02] Publish dated Markdown release notes beside the game and retain the repository changelog.
- [x] [SHIP-03] Validate completed checklist IDs against release notes and ship the checklist with each build.
- [ ] [UI-01] Verify normal title, account name flow, species selection, solo and host/join flows, with help and readable tooltips. Check name changes and reconnects.
- [ ] [UI-02] Fit inventory, hotbar, settings and recipe browser to the window. Verify drag, swap, split, drop, search and input focus in several window sizes.
- [ ] [UI-03] Check F3 coordinates, F5 cycle, Enter/T/slash, movement direction, crouch, sprint, rebinding, sensitivity, FOV and audio on a normal launch.
- [ ] [UI-04] Meet the intended HUD density and readability. Keep alignment, murders, health, mana, stamina and gold visible as appropriate.
- [ ] [SHIP-04] Run the full end-to-end loop in the same published build on clean solo and multiplayer saves. Include restart, packaging, logs and launch shortcut.
- [ ] [SHIP-05] Review every requirement against the handoff and both art references using actual gameplay evidence. Close the goal only when the full result is verified.
