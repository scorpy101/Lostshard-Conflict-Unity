# Lostshard - Conflict
## Game design and implementation handoff

Lostshard - Conflict is a standalone fantasy sandbox for solo play and persistent multiplayer. You leave town to find something worth bringing home, decide what to risk on the way back, and turn the proceeds into better gear, a stronger home, or a business. Other people can protect you, buy from you, follow you home, or take what you were carrying. Everyone starts lawful. What you do in the world determines whether you stay lawful, become a criminal, or become a wanted murderer.

This document is the target for Conflict. The original Lostshard standalone build is the gameplay and town-layout baseline. Its inventory, spellcasting, combat, existing Order and Chaos, and other working systems should carry forward. The scenic Conflict prototype is useful for experiments with seeds, travel, and art. Use the normal game entry point to prove the finished experience. Preserve a tagged, runnable copy of the original standalone, with separate save directories and a separate Conflict repository. The Minecraft server and its saves are separate from both.

## Art references

![Primary in-game visual target showing the four species, cottage, grove, trail, ruins, and Order skyline](conflict-references/world-and-species-target.png)

The target is a scene you can approach, turn around in, and capture from the running game. Build the image's depth and sense of scale. Put the small figures, trail, and cottage in the foreground, the weathered ruin and trees in the middle distance, and Order's pale walls and ring on the skyline. Use natural hills and cliffs, branching trees with layered canopies, grass and flowers that collect in patches, shaped rocks, stone seams, roof tiles, soft shadows, warm window light, and atmospheric haze. The path should invite you to keep walking, with more destinations revealed as it bends. Use the reference for composition, materials, and lighting. Use the existing Lostshard layouts for actual hub geometry and navigation.

![Companion concept showing a warm Order route and a moonlit approach to Chaos](conflict-references/order-chaos-routes-target.png)

Order's region uses warm stone, rust-colored roofs, green hills, open vistas, and late-afternoon light. The Chaos approach shifts toward colder forest and dark cliffs, with warm lava and a distinct portal glow. These are art directions for the respective environments. Both still live under a working day and night cycle. Small settlements, bridges, guard posts, and side trails should give the player landmarks along the way.

| Reference | What to carry forward |
| --- | --- |
| [Ragdoll sheet](conflict-references/ragdoll-sheet.png) | Round stitched cloth head, button eyes, tactile woven fabric, patches and seams. The bow is part of the reference appearance, with no wardrobe system. |
| [Flame Skull sheet](conflict-references/flame-skull-sheet.png) | Rounded ivory skull, empty sockets, a readable ribcage, and lighter limbs. The world image sets the smaller flame scale. Show animated, partly transparent flame tongues and a few embers, with warm light on the skull. |
| [Lizard sheet](conflict-references/lizard-sheet.png) | Round lime-green head, small snout, darker spots, pale belly plates, short limbs and a curved tail. |
| [Ghost direction](conflict-references/ghost-skull-direction.png) | Preserve the existing skull-like face, transparent blue body, hover, and taper into a curled tail. Keep the dark sockets and readability against both daylight and dark backgrounds. |
| [Existing in-game lineup](conflict-references/in-game-character-lineup.png) | Baseline capture for comparison. Match the concept's proportions, material depth, and sense of place in the running game. |
| [Title lettering](conflict-references/title-lettering-reference.png) | Rounded geometric strokes for the Lostshard title and selected headings. Keep item descriptions, settings and chat legible at small sizes. |

These are four fixed cosmetic choices. There is no player clothing or color picker. The four supplied Meshy archives are the starting mesh and texture assets: Patchwork Button Buddy, Emberbones, Puddle Sprout, and Glowboo. Rig and revise them against the images. Species share hitbox, collision, reach, speed, and combat timing. Ghost hover is visual. Use mostly calm default faces. Lawful can look gently warm, criminals neutral and unreadable, murderers more severe. Expressions stay subtle and do not replace the visible alignment rules.

Share gameplay animation timing across species. Build readable walk, sprint, crouch, jump, swim, idle, attacks, casting, harvesting, hit reactions, and death. Plant feet on slopes and make swings land at the actual hit frame. In first person the right hand begins high, travels down and inward toward screen center, then returns to rest. The sword should read as a deliberate downward strike with a windup and follow-through. Ghost can drift, the lizard's tail can counterbalance, and cloth can settle on turns. Save species-specific taunts for after the core animation set. Guards, bankers, and vendors draw from the same four species. Guards wear recognizable iron protective gear at player scale. Vendors may have a small profession marker. Use floating names with [Guard], [Vendor], and [Banker] as appropriate.

## How this differs from Minecraft

| Familiar interaction | Conflict's reason to use it |
| --- | --- |
| Place blocks quickly and build a house yourself. | The home is a place to bring loot, bank your progress, sell goods, and defend what you built. Buy common materials with proceeds from a hunt or gather them yourself. |
| Mine, chop, fish, craft, and explore. | These are useful trades. Advancement comes primarily from PvE, gold purchases, trade, and contested loot. Mining specializes in useful materials and optional earnings. |
| Travel out into a large world. | Roads, patrols, portals, villages and ruins give trips destinations and risks. A good haul changes how you plan the way home. |
| Fight in real time. | Alignment, guards, loot on death, reagent supply, timed spells, player skill, and clan relationships give a fight consequences. |
| Build with grid controls. | Render organic land and authored architecture around construction. Use sloped roofs, arches, beams, stairs and window frames on the grid. Keep snap rules simple. |

## A good first hour

1. Name your character and choose a species. Wake up lawful at Order with an empty carried inventory. Give the player a short optional introduction to the bank, guards, market, claims, and spells.
2. Accept a modest hunt or follow a road to a ruin. Learn to read a creature's windup, dodge, strike, and pick up the loot it drops. Take a side trip for useful materials if desired.
3. Carry the haul back. Spend gold on a basic piece of gear or buy a bundle of building materials. One successful early outing should make a first shelter realistic without a mining grind.
4. Make a small claim, place a floor, walls, roof, and door, and learn how a Mark and Recall can change the trip home. The next trip should feel different now that you have somewhere to return to.

Longer-term choices include harder region hunts, trading and running a plot shop, becoming a specialist, improving gear, investing in a better plot, hunting wanted players, preying on travelers, and contesting clan events. Solo uses the same rules, items, towns, and progression. PvP and player-clan opposition arise when other players join.

## Law, combat and loss

- Everyone starts blue and lawful. Attacking a protected lawful player can flag you gray as a criminal. Killing protected players accrues murders and can make you a persistent red. Lawful players can defend themselves and pursue wanted murderers while remaining lawful. Define the rules for self-defense, assists, mistaken attacks, witnesses, and expiration as explicit server rules. Make legal target status clear before a player commits.
- Order's guards offer safety where they can respond. They punish flagged aggression and can respond to calls near guarded posts. The wilderness and Chaos retain the risk of attack. A red can hunt creatures, assault blues, fight reds, trade and build. An atonement path in Chaos can restore lawful standing. Clans can contain members of any alignment and do not override the justice rules.
- Aim, movement, cover, windups, stamina, casting time and reagents should matter alongside gear. Make a hit audible and visible through a clear reaction and restrained knockback. Show incoming damage through reaction and feedback as well as health loss. Include regional animals, docile and fleeing creatures, and enemies with distinct attacks. Spawn dangerous creatures at night in suitable regions without making the entire map hostile.
- Player death places the items actually carried at the death position in a compact cluster with a brief outward tumble. Gold, tools, gear, materials, scrolls and reagents can be recovered or looted by a rival. Learned skills and spells, banked gold, and secured home storage stay. Respawn with the appropriate faction response and allow the player to return for survivors of the drop. Older piles remain separate. Validate placement so loot can be reached, including on slopes and near stairs, water or lava. Creature deaths leave the same kind of readable ground pile, populated from their own drop tables. Separate the presentation from the authoritative item transaction, with one successful pickup per item. Mutual practice can be configured to keep belongings.

## Towns, trade and property

**Order.** Preserve the original town footprint and identity from the working Lostshard build. Keep its tall perimeter walls, four compass exits with readable blue ORDER signs, broad streets, guarded approach, market, Welcome Hall, and bank facing the central plaza. The center has two climbable stairs, one light and one dark, that lead to a full walkable garden ring with trees and supporting columns. Keep the upper ring, clear headroom and wide steps. The original standalone is the layout reference for the existing columns, buildings and interiors. Make the city large enough for the inner structure to have breathing room. Keep the four market roles, banking function and guard posts, with guards near entrances and paths. Retire the generic outfitter role and give any necessary stock to named specialists.

**Chaos.** Preserve the connected, guard-free underground town and its bank, forge and vendors, atonement shrine, and cake tree. Keep two real walkable exits: the main skull-mouth approach and a rear route. The skull is monumental and three-dimensional, with abundant lava flowing from both eyes. The skull, lower hall, vendor area, tunnels, stairs, and both surface landings must connect correctly. Validate the floors and the teleport arrival points independently of how they look. Use strong ambient orientation cues and lamps against deeper colors.

**Economy.** Contracts, PvE encounters, ruins, bounties, clan events, shop trade, and contested loot are the main routes to useful rewards. Town smiths sell reliable gear for gold. Occasional equipment, scroll and rare-component drops give a hunt upside. Blacksmithy improves, repairs or modifies gear players already own. Sell common stone, timber and glass in both towns. Regional cosmetic finishes give each market character. Building style can hint at an owner's tastes or sourcing. Anyone can use purchased, traded or stolen materials to imitate it. Order's guards make a market trip safer. In Chaos, even a buyer carrying building supplies can be attacked before recalling home.

**Mining and crafts.** Keep Mining worthwhile with surface veins, roadside outcrops and compact quarries offering decorative stone, rare inclusions, and components for smiths. Higher skill should improve what you can recover and recognize. Raw mining yields useful materials and some money. Tune buybacks and node recovery so endlessly selling common ore does not outperform adventuring. Keep basic timed mining, chopping, tool tiers, simple crafting and cooking. Using a higher-tier tool should speed a suitable task. An upper chop leaves a standing trunk; felling at the base drops the remaining tree. Fishing supplies food and saleable catches. Make these optional ways to contribute to the economy and avoid mandatory cave and tool-tier ladders for gear upgrades.

**Plots.** Build on unclaimed land and on claims where you have permission. Anyone can edit an unclaimed structure. Claimed walls and floors are protected, and the geometry still matters. A rival can enter through a flaw, an open door, with insider access, or by returning to a valid mark made after gaining access. Once inside, intruders can fight and take available drops and unlocked storage. Claimed plots support doors, locks, trusted builders, a boundary overlay for about ten seconds, gold-funded expansion, and an optional vendor that sells while the owner is offline. Pay to remove foreign marks or leave a discovered mark and set an ambush. Save permissions, blocks, chest state, vendors, and proceeds through restart.

## Skills, magic and clans

Train by use and specialize under a shared point budget. Allow lowering a skill to free points. Audit the original ten skills as a roster. The Conflict tuning proposal below keeps each relevant to the new loop.

| Skill | Role |
| --- | --- |
| Archery | Aimed ranged attacks and ammunition use. |
| Blacksmithy | Craft, maintain, repair and improve equipment. |
| Brawling | Unarmed combat and control. |
| Fishing | Catch food and valuable or unusual trade goods. |
| Mining | Extract and identify useful stone, ores and specialty deposits. |
| Survivalism | Read recent local trails and use wilderness knowledge. A trail goes cold with age or distance. Do not expose exact base coordinates globally. |
| Swordsmanship | Learn effective melee timing and sword techniques. |
| Taming | Befriend and manage eligible creatures. Validate persistence and combat permissions. |
| Lumberjacking | Improve woodcutting and yields, including specialist timber. |
| Magery | Cast spells with increasing proficiency and access to higher tiers. |

Learn spells from tradeable scrolls dropped by creatures, sold by other players, or available through appropriate vendors. Cast through commands such as `/cast teleport` and by binding spells to sticks. Both paths use the same authoritative rules. Magery tier, learned status, mana, reagents, cooldown, cast time, interruptibility and possible fizzle are defined per spell. Gather reagents, hunt for them, produce them where appropriate, and buy or trade them. Mark saves locations, Recall travels to one, Gate opens a crossing, and Clan Teleport helps clans regroup. Teleport can travel in the aimed direction through open air up to its range, finding safe footing without needing to point at a nearby block. Neither teleport nor portals should land a player inside solids or bypass a rule accidentally.

Use the original server as the parity checklist. Its registered spell families include Fireball, Heal Self, Ice Ball, Lightning, Teleport, Web Field, Clan Teleport, Mark, Recall, Permanent Gate Travel, Chronoport, Grass, Light, Create Food, Bridge, Wall, Flower, Moon Jump, Magic Arrow, Screech, Gate Travel, Heal Other, Respirate, Fire Field, Fire Walk, Water Walk, Force Push, Force Pull, Cleanse, Radiate, Silent Walk, Day, Perception, Unveil, Wrath, Envy, Lust, Greed, Sloth, Pride, and Gluttony. Verify individual effects and aliases against the original source before assigning parity. The present standalone implements a smaller spell set. Keep a per-spell migration table as spells are integrated.

| Spell | Original rules | Conflict implementation and open differences |
| --- | --- | --- |
| Fireball, Heal Self, Light, Screech, Teleport | The registry includes Charmanderous Ballicus, Heal Self, Self Heal, Selfishius Healicus, Lightus Emiticus, Fearius Mobicus, TP, and Nearius Porticus. | Aliases resolve to the existing Firebolt, Mend, Light, Screech, and Teleport intents for both chat and stick bindings. Effects, costs and unlock parity still require individual review. |
| Mark, Recall, Gate Travel | The registry includes Runus Markius, Runus Teleporticus, GT, and Gatius Teleportus. | Conflict accepts these aliases, with optional mark slots 1–3. The Gate capture exercises chat and a bound stick with the original names. Timing, costs and restrictions still require a full comparison. |
| Moon Jump | Circle 3, Magery 20, instant self-cast, 20 mana, feather and redstone. Ten seconds of boosted jumps with fall damage disabled, two-second cooldown. The base spell can fizzle and consumes its reagents on a fizzle. Supports chat and a bound wand. | The aliases Moon Jump, Jump, and Leapius Soarius share the same server rules in chat and on a stick. Rune dust fills the redstone reagent slot. The standalone movement system currently has no standard fall damage to suppress, and Moon Jump fizzle and legacy unlock behavior remain open. |

Mixed-alignment clans share chat, permissions, headquarters, and travel tools. In king of the hill, one member claims the point and remains for the full uninterrupted claim. A different member can start after that claim completes. Three consecutive successful claims by the same clan win. Leaving or dying interrupts an active claim. A completed rival claim breaks the streak. Use three 200-second holds as a starting playtest value. Confirm whether the intended ten minutes applies to the full streak or to each individual hold, then tune rollover windows, inactivity, and rewards in play. Support rare creature events that reward a kill or delivery of a contested drop, plus hunts, bounties and corpse recovery that create organic fights. Keep event rewards useful without making the winning clan permanently stronger.

## World generation and streaming

Build a large finite world with a discoverable border and enough wilderness to hide remote homes. Two new seeds should place remote towns, roads, ruins, resource veins and premium rewards differently. Saving and reopening one seed should preserve its geography and changes. Recognizable authored Order and Chaos kits anchor each world. Fit suitable terrain around them and place them far apart. Begin with a reproducible two-seed region benchmark and expand by travel time, population, and encounter density.

1. **Plan the world.** From the seed and generator version, generate a coarse map of height, rivers, biomes and ridges. Choose suitable hub anchors and reserve hub, spawn, and portal footprints including safe terrain and exits. Place remote settlements, ruin and hunting sites, deposits, and buildable regions. Route roads after placement by weighing slopes and river crossings. Create bridges or passes where needed. Validate connections from both towns to their services, remote settlements, and both Chaos exits.
2. **Generate each chunk.** Use stable results from the world seed, coordinates, and generator version. Sample height and biomes in world coordinates including a border shared with neighboring chunks. Generate smooth hills and cliffs visually. Keep an editable grid or volume for selected excavation and building, and use matching collision surfaces. Use fixed anchors for trees and claims. Neighbor-dependent geometry receives a one-cell or appropriate mesh margin. When an edit touches a seam, invalidate both chunks.
3. **Stream by relevance.** Load critical collision and near geometry first, midrange simplified terrain and trees second, and low-detail distant silhouettes last. Distant towns should be visible as landmarks before their interiors or NPCs load. Queue generation and meshing off the render thread, discard stale work when a player moves away, and cap uploads and integration per frame. Batch materials and instance repeated foliage and props. Preload safe landing areas for gates, Recall, and portals. Use distance hysteresis and a bounded cache to limit churn.
4. **Simulate and save.** In multiplayer the server owns inventories, loot, AI, skills, combat, movement checks, spells, claims, and transactions. Simulate around active players and events. Unoccupied distant bases live in saved data with elapsed-time rules for eligible systems. Store the seed, generator version, authored layout versions, and edited terrain as deltas. Save placed pieces, plot rights, inventories, drops and NPC stocks independently of the mesh files. Keep item transfers atomic through reconnect and restart.
5. **Keep routes meaningful.** A portal is a shortcut with a predictable exit and possible guard response. Roads, crossings and wilderness alternatives give a slower way around. Survivalism provides local and fading leads. Remote plots trade discretion for long travel and slower access to towns and aid.

## Player experience and implementation

- First-person by default. F5 cycles rear third person, front third person, and first person. WASD and mouse look, Space jump, Left Shift sprint, Left Ctrl crouch, I inventory, left-click attack or gather, right-click place or use, E contextual interaction where the prompt calls for it, Enter or T for chat, slash to start a command, F3 coordinates. Offer rebinds and settings for mouse sensitivity, invert Y, FOV, audio and render distance. Check controls physically in every camera mode.
- Main menu uses the Lostshard spiral and species cards selectable by click, with a centered, gently rotating mouse-draggable preview. Require a name bound to the account for solo and online play, with a roughly monthly rename limit. Provide Play Solo, saved worlds, join, and a Start Server button. Use Esc for resume, settings, help and return to menu. Help explains current bindings, casting, inventory, banking, claims and armor. Launch the game from one icon with logs in the game directory. Provide operator commands for creative mode, item grants and teleports.
- Inventory fits the window, with movable item stacks between inventory slots and any open hotbar slot, splitting, swapping, dropping and searchable recipe categories. Empty slots look empty. Keep the HUD small with alignment, murders, health, mana, stamina and gold. Put skill, clan and plot details in their own panels.
- Keep a custom engine as the project direction. Existing C#/.NET client, protocol, and authoritative server code are available. Reuse simulation and content before changing renderer technology. The WPF playable client is the baseline for mechanical parity, and the OpenGL experiment is a candidate renderer, subject to actual visual and performance results. Share server rules between solo and hosted play. Keep content definitions for loot, spells, items, creatures, vendors, and quests in documented editable data. Keep executable behavior and validation in readable code.
- For visual quality, implement physically based textured materials where supported, directional shadows, ambient and sky lighting, terrain blending, local emissive lights, haze, water reflections or approximations, and deliberate exposure. Use useful topology and surface detail near the player. Distant geometry should get cheaper. A smooth tree silhouette and believable shadows matter as much as adding polygons. Establish the render target on the machine used for playtests before promising a frame rate.

## Release checks

1. Start from the original playable systems. Verify normal launch through character select, new solo world, movement, inventory, drag and drop, casting from chat and a bound stick, combat, and saved reopen. Test both camera sides and the downward strike.
2. Build a shippable route from Order through a homestead and ruin toward a portal and Chaos. Compare screenshots from actual play against both concepts. Inspect interiors, shadows during motion, silhouette at multiple distances, and the fire and ghost against light and dark backgrounds.
3. Complete the loop: reach a hunt, fight, collect loot, sell it, buy gear or materials, return to claim and build. Repeat after dying and returning to the dropped items. Verify enemy drops and bank protection.
4. Verify Order's four exits and both spirals, all Chaos routes and both exits, portal landings, floors, collision, saves, then two players on distant routes. Profile frame times, chunk stalls, memory, network throughput and server tick times at cold and warm loads. Test with separate seeds to prove discovery changes between worlds.
5. Validate two players in combat, guard response, lawful defense, stolen loot, locked property and a complete three-claim clan event. Publish to the Conflict shortcut once these flows hold together in the same build.

Open tuning items include the world extent and travel targets, gold payouts and vendor pricing, drop lifetimes and public pickup rules, crime timers and atonement costs, skill caps, cast costs and event rewards. Prototype values are test values. Preserve the source documents and baseline behavior as evidence for any changes.

## Source map for the developer

- [Original standalone design](../DESIGN.md) supplies the earlier gameplay and detailed town baseline. Where it describes a fixed map or mining-led progression, follow the updated Conflict direction in this handoff.
- [Conflict implementation draft](../CONFLICT-DESIGN.md), [Conflict guide](../CONFLICT-GUIDE.md), and [Code guide](../CODE-GUIDE.md) explain the existing branches of implementation and how to build them.
- In the separate Lostshard server source, inspect `modern-source/src/dev/scorpyx4/lostshard/`. `skills/SkillType.java` and `sorcery/spells/SpellType.java` enumerate legacy mechanics. Skill listeners, spell implementations, command handlers, and drop tables are the starting point for behavioral parity.
- In the new project, start with `preview/Preview.cs` for the normal entry point, `preview/Play.cs` for input and gameplay, and `protocol/` and `server/` for shared rules and authority. `protocol/Assets/` contains the existing landmark data for Order and Chaos. `preview/Conflict/` contains the limited seed and expedition prototype for selective use.
