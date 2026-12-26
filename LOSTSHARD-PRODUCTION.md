# Lostshard Conflict production checklist

Use this as your work queue. Check a box when you have played the result in Unity. Use UNITY-BUILD-MANUAL.md for individual procedures and UNITY-INTEGRATION.md when an asset needs server state. The dimensions and progression below are proposed starting points.

## First assignment — one finished bay of Order's bank

- [ ] In the current playtest, stand on the road facing the bank. Save that camera view and measure the existing entrance, counter height and player clearance. Sketch the front and side on paper. Keep the front and both front corners open.
- [ ] In Blender set units to Metric. Make one column with a broad foot, tapered shaft, carved capital and narrow brass band. Put its origin at the center of the foot. Make the roof beam a second object. Apply rotation and scale. Duplicate the column to build one entrance bay.
- [ ] Add a shallow bevel to edges that should catch sunlight. UV unwrap. Start with three reusable materials for pale cut stone, aged brass and dark blue enamel. Check it from player height beside a human-sized figure.
- [ ] Keep the editable .blend in ArtSource. Export selected meshes as FBX to the project's exports folder, then import into Unity. Make a prefab with the model as a child and simple collision on the solid columns. Stand in the doorway, walk between columns, inspect both corners, then re-export one changed detail to verify materials and placement survive.
- [ ] Record a screenshot from the original road view. Approve the shape and color here before using the piece throughout town. This bay becomes part of the finished bank.

## Towns and world

- [ ] Assemble each town from nested Unity prefabs. Model individual pieces or coherent walkable structures in Blender. Keep terrain, NPCs, lighting, signs, magical effects and interaction points independently editable. Assign a single source for each landmark in the playtest scene to prevent doubled meshes.
- [ ] Order kit: wall span, corner tower, open gate, bank bay, teller counter, vault window, welcome hall with flag, shop frontage, bracket lantern, road, bench. Draw paths from spawn to bank, three vendors and each exit. Face entrances toward roads. Move buildings to widen those paths while preserving character scale.
- [ ] Spiral: build one continuous climb with a landing. Duplicate and rotate 180 degrees about the waterfall axis. Give one climb an ivory/gold material and the other obsidian/violet. Join both landings to a broad, closed garden ring. Add water down the open center, green planters on the rim and tall supporting pillars. Walk both routes in both directions with the actual controller.
- [ ] Chaos: build a vertical section first. Mark spawn on the dark soil patch, the first climb, the lava cavern, the market gallery and the skull exit. Connect those five points before dressing the cavern. Make the skull's mouth passable, with sockets for separate lava effects. Reuse the timber stairs and bridge kit at several elevations. Keep vendors unguarded. Place the cake tree where it serves as a landmark.
- [ ] Reuse owned terrain, grasses, rocks and trees. Place vegetation after testing sightlines. For seeded placement reserve both town footprints, gate approaches and underground volume before scattering foliage or ore. Measure travel time between factions and choose the minimum separation from that test. Load the same seed twice and compare positions.

## Characters, animation and inventory art

| Actor | Model and rig | Clips to author or reuse | In-game acceptance |
|---|---|---|---|
| First player, Ragdoll | One base body, simple outfit, shared biped skeleton, hand and back sockets | Idle, walk, run, strafe, turn, crouch, jump start, airborne loop, land, punch, chop, mine, pick up, place, equip, cast, flinch, fall and get up | Feet stay planted, tools meet the target, controller owns movement, remote player sees the same action |
| Guard | Reuse biped and locomotion with uniform and shield attachments | Patrol, look around, alert, chase, attack, stagger, return to post | Guard reacts to the correct alignment and stops chasing at the intended boundary |
| Banker and three vendors | Shared biped with role-specific clothing and counter props | Idle, greet, offer item, return to idle | Interaction stays reachable across the counter. Sign or prop identifies trade from the road |
| Briarback dungeon enemy | Separate quadruped rig with clear head and shoulder silhouette | Idle, patrol, alert, chase, attack anticipation, strike, recover, hit, death | A player can read the attack, dodge, defeat it and collect the reward exactly once |
| Lizard, Ghost, Flame Skull | Fit lizard to biped bones where proportions allow. Give floating species their own rig and movement | Lizard adds tail motion. Ghost and skull use hover idle, drift, rise, descend, cast, hit and dissipate | Species can traverse the same doors and stairs. Test each from both camera views |

- [ ] For each rig, test deformation at shoulders, elbows and knees with three extreme poses before painting weights in detail. Export a rest pose, idle and walk first. Add one action at a time. Match contact frames to game feedback and have the server decide rewards and damage.
- [ ] For each item create one catalog entry with stable ID, name, stack limit, icon, held mesh if needed, action and recipe. Render transparent inventory icons from the same Blender camera and lighting. One ore model can supply the node, small inventory icon and loose chunk silhouette with material variants.
- [ ] Verify a new character can acquire, split, move, equip, drop, recover and save an item. Reconnect with a second client watching. Check full pockets and tool consumption from the selected stack.

## Gathering, construction and the economy

- [ ] Start with timber, surface stone and iron. Give stone and iron different silhouettes and exposed veins. For each node supply intact, chipped and depleted appearances, hit sound, impact particles, tool requirement and loot. The server assigns a stable node ID, validates reach, grants the final drop once and controls regrowth. Test two players striking the same node.
- [ ] Use stone for starter tools and foundations. Use iron for better tools, armor and fittings. Introduce a rare crystal or diamond after one desirable recipe and a dungeon source exist. Record time to first tool, first shelter and first upgrade before tuning drop rates.
- [ ] Building plan: equip plan, choose foundation, rotate ghost, snap, confirm placement. Add floor, wall, doorway, door, roof and chest. Define dimensions and snap sockets once in Blender. Show why a placement fails. Server checks plot permission, support, overlap and cost before saving the piece and consuming items.
- [ ] Finish a complete route: spawn in Order → gather and craft → enter a dungeon → defeat a mob → collect gold → bank it → obtain claim → build and secure shelter. Decide explicitly whether claiming costs coins. Current playtest rules allow free claims. Test save/reload and another player trying to build on the claim.
- [ ] Add the equivalent outlaw route from Chaos, then clan invitation, shared claim access, guards, skills and one spell with a reagent cost. Verify each permission and resource change from two clients.

## Work rhythm and automation

- [ ] Keep one asset in progress. For each session write the asset, the next physical action and the playtest that proves it works. At the end save one screenshot and the next unchecked step. Use the time spent on the first bank bay and first rig to estimate the rest.
- [ ] After the first approved import, save the Blender export preset, reusable materials and Unity prefab template. After three successful manual imports, automate batch export, scale and pivot checks, missing textures, icon renders and import reports. Have batches write to a staging folder and preserve hand-edited prefabs.
- [ ] Spend local TRELLIS time on freestanding decorative props when useful. Hand-author walkable openings, snapping pieces and deformation topology. Judge textures at player distance before increasing resolution.
- [ ] At each milestone run a Windows build, reconnect after a server restart, play the newest route and record frame rate on your target machine. Tag a working version before the next milestone. For an outside playtest, give a new player only the launch instructions and watch where they first get stuck.
