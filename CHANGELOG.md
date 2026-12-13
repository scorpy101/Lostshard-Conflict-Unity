# Lostshard - Conflict changelog

`+` Added, `~` Changed or fixed, `-` Removed.

## Unreleased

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
