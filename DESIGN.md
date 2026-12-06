# Lostshard standalone game design

## The experience

Lostshard is a persistent multiplayer fantasy sandbox about venturing out for something valuable and making it home. A rival can spot a player carrying rare loot when they're low on reagents and wearing gear they wouldn't choose for a fight. A player can still turn the encounter by baiting a costly cast or calling a clanmate to intervene. Aim, movement, matchup knowledge, and supplies all matter.

A settlement can become a home, a shop people return to, or a clan headquarters. Players place and remove blocks directly, with enough control to build one piece at a time or dig underground. The standalone game uses original art, terrain, locations, and encounters. Cube World is the visual reference for terrain, characters, creatures, and props. Aim for bright colors, clean voxel silhouettes, and a small-scale fantasy adventure feel. Gameplay defaults to first-person. F5 toggles between first-person and a third-person camera behind the character. Default PC controls are WASD and mouse look, Space to jump, Left Shift to sprint, Left Ctrl to crouch, and I to open inventory. Use left click for primary actions such as strikes and breaking blocks, and right click for contextual actions such as interacting and placing blocks. The exact bindings can be tuned.

## Visual direction

- Shape wilderness regions with broad graded hills, irregular ledges, terraces, and clear changes in elevation. Use a finer terrain mesh for the natural landscape and keep the placement grid readable where players build. Use distinct biome palettes, clustered voxel foliage, and landmarks that read from a distance.
- Give original characters and creatures compact proportions, expressive faces, and equipment that reads clearly in motion. Use compact faceted meshes for characters, trees, and props. Taper limbs, bevel silhouettes, and layer hair and equipment so details can be smaller than the blocks players place and dig.
- Use clean color groupings and soft directional lighting to make terrain steps and character silhouettes easy to read. Carry the same palette and proportions through settlements, gear, and spell effects.
- The first visual benchmark is one original wilderness scene with a hillside, trees, a shelter, and an equipped character. Evaluate the scene at normal play distance and in both camera modes.

The opening flow lets players create and preview a Ragdoll, Flame Skull, Lizard, or Ghost before choosing a server. Species are cosmetic. Round heads, small bodies, and expressive faces give the adventurers a playful look. The ragdoll has visible seams and stitches. The Flame Skull has a friendly skull and animated fire. The lizard has green skin, slit pupils, a short snout, and a curled tail. The ghost has a translucent face and hovers without legs. They all share the same gameplay hitbox. Armor is a single craftable outfit. The first recipe is an iron brigandine made at a town workbench. Wearing it grants modest physical damage reduction. Hair and beard are separate from clothing. Shirt, pants, shoes, scarf, belt, hat, and pack have independent colors. A player can omit headwear, facial hair, scarf, belt, or pack. The profile and multiplayer player appearance both preserve clothing choices and colors. Third-person movement uses an articulated body with idle, walk, sprint, jump, and swim poses. Cosmetics should attach to the same joints as the body parts they cover. The playable slice connects character selection to a persistent server session.

## Survival gameplay

- Start empty-handed. Punch trees for timber, shape it into planks and sticks, then craft wooden tools. A wooden pickaxe opens stone gathering. A stone pickaxe opens copper, and a copper pickaxe opens iron. Axes make timber gathering faster. Craft a sword before taking on stronger wildlife. Give miners, gatherers, and crafters supplies worth trading with fighters and spellcasters.
- Use direct block placement, removal, and excavation to make shelters, walls, paths, basements, and tunnels. Keep material costs and tool feedback legible. Tool recipes, yielding resource nodes, and a first workbench are the first progression milestones. Terrain excavation is playable in multiplayer. Cooking and larger building projects follow.
- Tie creatures, harvests, and drops to regions. The spawn routes should have manageable early wildlife and abundant starter materials. Forest interiors, quarries, caves, and remote ridges should have distinct creatures, attack patterns, and resources worth carrying home. Include passive wildlife as well as hostile mobs. The current server regions have western Briarback packs, Emberwisps beyond Ashwatch, and meadow hares that flee from players. The server resolves all their health, windups, attacks and loot.
- Give food and shelter a role in long expeditions. Start with food that restores stamina or helps recovery and tune hunger, food availability, and durability against the risk of losing loot.
- Make the blue capital and gray/red refuge substantial authored hubs. The blue capital needs guards, a bank, outfitter, workbenches, market space, roads, and clear exits into the wilderness. Order uses the supplied Minecraft layout as its reference. The Welcome Hall is the lawful spawn, the fountain spiral joins a full upper garden ring, eight piers support it, and the market keeps the original four shopkeepers. The existing stone walls and towers follow the original footprint, scaled horizontally by 32% east–west and 22% north–south. The Welcome Hall, bank, market, streets, and guards have more room around the unchanged central garden. The main courses rise about 10.6 meters, roughly three quarters of the way to the garden floor. The saved blue ORDER lettering remains over all four compass gates. Roads through the outer wards lead to the wilderness. Guards are stationed at several posts around Blue Gate. Chaos is a guard-free underworld with an atonement shrine, bank, shops, a forge, and two passages to the surface. The main passage emerges through the mouth of a volumetric stone skull. Two broad lava flows spill from its eyes and fan out on either side of the passage. The rear passage offers another way out.

The multiplayer survival loop starts with timber gathered by hand, then advances through wooden and stone tools. Both town workbenches support the copper pick. Mining and woodcutting train through use. Timber, stone, and clay recipes supply the building inventory. Berry bushes provide portable food. Gathering nodes have finite yields shared by all connected players and recover between visits. Players can fell forest trees with repeated axe blows. A close chop does more damage. A base cut drops the crown and all remaining timber, while an upper cut leaves the base standing. Timber lands in a bundle players can collect. Tree trunks block walking and line of sight. Players can use a pick to dig exposed natural terrain and retrieve stone. The server applies claim protections to each vertical column and reserves hub and river foundations. Excavation persists with player blocks, and the client rebuilds affected terrain chunks.

## World, safety, and death

- Handcraft landmarks and both spawn hubs in a finite shared world. Start with one compact region for invited testing. A much larger fixed map is a candidate for the long-term world. Size it around travel times, active population, and how often players should cross paths. Map authors can generate wilderness offline, then shape and review it before shipping. Runtime wilderness generation remains optional. Carry player-built changes and excavations across server restarts.
- PvP is available throughout the world. The blue spawn is the only hub with guards. Within their reach, guards punish flagged attackers. A structurally sound base offers practical safety through its layout and access controls.
- Attacking a lawful player temporarily flags the attacker as a criminal. Repeated murders lead to lasting outlaw status. Criminals and outlaws respawn in Chaos at Ashwatch, with banking, vendors, and an atonement shrine. Players can atone to regain lawful status.
- Open-world defeat drops a satchel containing carried gold, materials, crafted tools, collected scrolls, and stored reagents. Other players can loot it before the owner returns. Learned spells, banked gold, and character progression stay with the player. Mutual meadow sparring keeps belongings.
- At the blue spawn, a new player can learn banking, guards, and basic survival or skip the guidance and gather supplies on their own. Claiming a small shelter plot should be achievable in the first hour.

Keep the default HUD to alignment, murders, health, mana, stamina, and gold. Open skills, clans, bank, or plot management from inventory. The plot panel can show the owner's boundary for ten seconds. Crafting recipes can be searched and filtered by category.

## Building and plot ownership

The multiplayer prototype uses one 13-by-13 plot per local profile and one trusted builder. The server persists plots in the same world save as block edits and reserves the hubs and Willowbank shelter. Charging gold and supporting larger plots and multiple roles are later economy and permissions work.

- Build on unclaimed land or a plot where you have permission. Anyone can edit structures on unclaimed land. Place and remove blocks with direct controls. Use the same basic interactions for walls, roofs, basements, tunnels, and hidden entrances.
- Wooden doors can be crafted, placed on a floor, and opened with E. Door controls on claimed land follow building permissions. An open door allows anyone through. Claim protection prevents enemies from simply breaking their way in. An intruder can use an overlooked opening, follow someone through an open door, return to a previously saved mark, or get help from an insider.
- Inside, an intruder can fight occupants, loot their drops, take unlocked storage, use visitor-accessible objects, and set a magical mark. Craftable storage chests start unlocked. Plot owners can lock them. Secured storage follows plot access permissions. Stored materials and locks persist with the world.
- Owners can pay to clear outsider marks. If they know where an intruder will arrive, they can leave the mark in place and set an in-game ambush with a chance to take the intruderâ€™s drops.
- A plot owner can stock a vendor whose listings remain available while the owner is offline. Player listings and bank balances persist. The first vendor trades rune dust at a player-selected price; sellers receive bank gold even while offline. Vendors give hunters a route to sell scrolls and give other players a way to acquire them without hunting every source.

## Combat, practice, and sorcery

- Give players readable attacks and enough commitment that a costly move can be baited and punished. Test whether a player who aims and moves well, understands the matchup, and manages supplies can overcome an advantage in equipment.
- Improve skills by using them. A shared point cap creates tradeoffs, and players can lower a skill to make room to train another. Starting caps, training rates, and the allocation across combat and trade skills are tuning decisions.
- Monsters can drop specific tradeable scrolls. Learning a scroll adds its spell to the characterâ€™s spellbook. Players can buy or trade for scrolls obtained by other players.
- Spell checks include Magery tier, mana, reagents, and cooldown. Difficult spells can fizzle. Some casts take time and can be interrupted. Each spell defines which restrictions apply. Costs on fizzle and interruption need playtest tuning.
- Reagents come from gathering, hunting, production at bases, basic NPC stock, and player trade. Running low should create a choice about when to retreat. Test an interruptible return spell whose reagent cost matters on the way home.
- Marks and travel spells are world mechanics. The dedicated server verifies the destination, cast cost, and whether the mark still exists at the moment travel resolves. The multiplayer prototype has three persistent mark slots. Recall casts for 1.75 seconds, uses 25 mana and one rune dust on success, and has an eight-second cooldown. Marks are allowed inside other claims. An owner can spend 20 bank gold to remove outsider marks. These are playtest values.

## Clans and events

Clans give players shared headquarters, chat and access controls, and a way to teleport to clanmates. Winning events can grant temporary perks. The multiplayer prototype includes a private clan channel and Rally to an online clanmate. Rally checks membership, recipient availability, safe footing, and plot permissions at cast completion. Movement and damage interrupt it. Chat history and the incoming-Rally toggle are session state.

- **King of the hill.** One member occupies a claim spot for each timed claim. Leaving or dying ends their active claim. A different member of the same clan can start the next claim after the prior one finishes. Three consecutive completed claims by one clan win. The prototype uses three 200-second claims. A completed rival claim resets the streak, as does failing to start another claim within 45 seconds. An interrupted claim scores nothing. The winning clan receives ten minutes of extra hunt gold. Clan membership, headquarters, and earned bonuses persist.
- **Rare-creature race.** A hunt can reward the first kill or require the drop to reach a hand-in point. In the delivery format, a rival can intercept the carrier and turn in the drop. Treat these as event variants for testing.

## Implementation

The first release target is a keyboard-and-mouse Windows client and a Windows dedicated server for a small invited group. Both run independently of the existing server. Use C# and .NET 10 for the initial implementation. Build the game loop, voxel world, simulation, rendering pipeline, and game systems in the project. Evaluate focused libraries for windowing, graphics, audio, and data storage when their integration is needed. The project requires no premade game engine.

- Start with a client and a headless server plus shared definitions for messages, units, and world coordinates. The server owns movement validation, simulation, inventories, transactions, spell resolution, claims, and scoring. The client handles input, rendering, and presentation. Begin with reliable TCP and test movement latency before choosing whether to add another transport.
- Represent the world as bounded chunks of block IDs. Load the authored map as chunks and store player edits as persistent deltas. Use the same chunk format for authored terrain and terrain generated offline. Load and stream nearby chunks as players move. Revisit runtime generation only if the world design calls for it. Keep saves versioned for changes across playtests.
- Use a fixed simulation tick with versioned player commands and snapshots. Add local movement prediction and remote interpolation if playtest measurements show they are needed. Reject out-of-bounds edits and recheck permissions server-side before mutation.
- Store persistent player and world data with a transactional save strategy. Inventory transfers, death drops, purchases, and their balance changes must survive restart without duplication or loss. Keep test server storage separate from the existing world.
- Default hosting to loopback. The LAN playtest mode can bind one private IPv4 interface and enables TLS with an invitation-pinned host certificate and a rotating admission key. The client verifies it before sending profile identity and game data. LAN access uses a shared host invitation. Per-player admission and hosting beyond the local network remain future work.

### Language choice

Keep the client and dedicated server in C# on .NET 10. The loopback prototype already builds and runs on Windows, and both programs can share protocol types and world data. Profile terrain generation, chunk meshing, rendering, and the server tick once the first scene runs with multiple players. Use compact chunk buffers and avoid per-frame allocations in frequently called code.

Java is a viable choice with low-level graphics bindings and would be attractive if familiarity with the existing Java code became the overriding priority. The standalone still needs its own world, rendering, and simulation. Python fits offline tools such as converting palettes or validating voxel asset files. C++ is worth considering for a specific native subsystem if profiling exposes a bottleneck that warrants it.

### Performance benchmark

Use C# through the first terrain benchmark, then review measured results. Test a representative finite map with the intended terrain and character detail. Choose a Windows hardware target and an invited-player count before recording results. Measure frame times during traversal and rapid block edits, server tick duration with several active players, and bandwidth and movement responsiveness while downloading chunks under simulated latency.

Mesh exposed block faces, cull off-screen chunks, and rebuild only chunks affected by an edit. Stream nearby terrain and incremental edits. Check whether TCP stays responsive when chunk transfers and movement updates overlap. Profile bottlenecks before deciding whether a subsystem or the language needs to change.

## Build order

1. **Process and protocol bootstrap.** Build both Windows executables. Verify a versioned handshake on loopback and a clean failure when the server does not respond.
2. **Gather, craft, build, save.** Build the voxel view, movement, chunk synchronization, starter resource gathering and mining, tool recipes, block placement, digging, and server-side persistence. Verify a player can craft a tool from gathered materials, use it to unlock a resource, and build with the proceeds. Verify two clients see the same edit and it survives restart.
3. **Fight and get home.** Add aimed combat, stamina, inventory, recoverable drops, guarded and outlaw hubs, and a small reagent-based spell kit. Verify a chase, an interrupted return cast, and a recovery run.
4. **Claim, mark, trade.** Add plot rules and permissions, locks, marks and paid cleansing, player vendors, scroll drops, and transactional sales while the seller is offline.
5. **Play as clans.** Add shared access, chat, clan travel, and the three-claim event. Include the rare-creature event as a follow-on variation.

## First invited playtest

The first invited playtest should cover all six scenarios below. Development builds can exercise them as each system lands.

| Scenario | What to observe |
| --- | --- |
| Valuable loot run | The carrier notices a pursuing rival and makes a meaningful decision about escape, help, or fighting. |
| Small-kit duel | Aim, movement, baiting, resources, and preparation influence the outcome. |
| Claim intrusion | Direct block edits are denied to rivals. An overlooked opening or a valid mark allows entry. |
| Two hubs | The blue guards respond to a flagged attacker, and the outlaw hub supports continued play. |
| Scroll and vendor trade | A creature drops a scroll that changes hands through a player's vendor while the seller is offline. |
| Clan claim event | Two clans compete for the spot, claimants can rotate between finished claims, and a clan wins after three consecutive claims. |

Set numeric balance values after playing these scenarios. Before wider testing, confirm drop categories, guard reach, murder thresholds and atonement, skill caps, spell costs, plot upkeep, and claim interruption rules.
