# Lostshard: Conflict Unity

The complete Unity project and C# source are in this repository. For a working development copy, install [Git LFS](https://git-lfs.com/) and clone with:

```powershell
git lfs install
git -c core.longpaths=true clone https://github.com/scorpy101/Lostshard-Conflict-Unity.git
cd Lostshard-Conflict-Unity
git lfs pull
```

The GitHub **Code > Download ZIP** option includes code, but large art files may be LFS pointers. Use the clone above for editing the full game.

The optional [Windows playtest](https://github.com/scorpy101/Lostshard-Conflict-Unity/releases/latest) lets you try the game without Unity: download **Lostshard-Conflict-Unity-Windows.zip**, extract the entire ZIP and run **Lostshard.exe**. Windows 64-bit and the [.NET 10 runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) are required for the bundled local server. Keep Server and Lostshard_Data beside the executable. Create a character name and a singleplayer world from the title screen. Multiplayer Join needs a reachable server supplied by the host.

This is a development playtest: manual visual/feel, long-session and graphical multiplayer acceptance remain open. The current checkpoint includes Order, skeleton variants, animated first-person arms, gathering, inventory/crafting, modular building and wildlife combat. See [current direction](docs/CURRENT-DIRECTION.md), [active tasks](docs/ACTIVE-TASKS.md) and [verification checkpoints](docs/IMPLEMENTATION-PHASES.md).

## Open the Unity project

1. Install [Git LFS](https://git-lfs.com/), run `git lfs install`, then clone this repository. On Windows, enable long paths with `git config --global core.longpaths true` before cloning. Large art files use LFS; GitHub's automatic source ZIP may contain pointers, so use a Git clone for development.
2. Add the **Unity** subfolder to Unity Hub and open it with **Unity 6000.3.8f1**. Allow the assets and packages to import.
3. Open **Assets/Lostshard/Scenes/Lostshard Playtest.unity**.
4. Install the .NET 10 SDK and publish the matching server from the repository root before using singleplayer in the Editor:

```powershell
dotnet publish server/Lostshard.Server.csproj -c Release -o _codex_build/wildlife-feedback17/server
```

Press Play and use the saved title menu. Existing personal saves, Unity caches and generated Windows builds are excluded from Git. Editable scenes, prefabs, materials, original art sources, authoritative server and shared protocol are included. Third-party assets retain their respective licensing terms.

## Earlier standalone documentation

The material below describes the inherited standalone preview and historical systems. For the current Unity game, use the instructions and checkpoints above.

# Lostshard: Conflict

Open the published `Lostshard.Preview.exe` to explore a generated world. Use
**WASD** to move, **Shift** to sprint, arrows or mouse drag to look, and **1–4**
to change species. Press **E** near a vein or portal. Use the seed buttons to
compare layouts or create a new one.

Follow the road over a seeded creek and timber bridge. Look for a working mill
wheel, the village's arched wayhouse, ruins, and the moving portal. Press **F5**
for a front view of the flame or the translucent Ghost, and **F6** to compare
daylight with the lantern-lit route.

Near **Open Homestead**, press **B** to build. Choose pieces with **Z/X**,
change the level using **Page Up/Page Down**, and rotate with **R**. Click to
place and right-click to remove. The preview saves the homestead per seed.
Follow the smaller fork beyond the homestead to find a second hamlet before
the trail rejoins the main road.

For the first offline expedition, follow the road to Wayside Ruin. Face the
Cragwolf and click to strike. Move aside when it lowers itself to lunge, then
strike during its recovery. Press **E** by the fallen wolf to recover its gold,
then return to Order's gate and press **E** to buy an iron sword.
Use **Open seed** to return to a world created with **New world**. **F3** shows
frame timing and coordinates, **F7** switches the render distance, and **F8**
takes the interface out of the view until pressed again.

This is an offline exploration and art preview. It has walkable terrain and
exterior landmarks. Persistent worlds beyond the homestead, claiming land elsewhere, guard response,
combat, multiplayer, and full structure collision remain to be integrated.

Read the [Conflict design](CONFLICT-DESIGN.md) and
[Conflict developer guide](CONFLICT-GUIDE.md). The original game stays in the
[Lostshard-Game repository](https://github.com/scorpy101/Lostshard-Game).

## Inherited standalone game

The instructions below describe the inherited systems. Run the Conflict
executable with `--classic` to reach their menu using a separate default profile.

A Windows client and dedicated server built with .NET 10. [Game design](DESIGN.md)

## Start playing

Install the .NET 10 SDK, then open this standalone folder in File Explorer.

1. Double-click the **Lostshard** desktop shortcut or **Launch-Lostshard.vbs** to open the game. Use **Start-Preview.cmd** when you want live terminal output.
2. Enter a player name, choose a species, and select **Play Solo**. Your name is tied to the profile and can change every 30 days. Select Ragdoll, Flame Skull, Lizard, or Ghost in the character creator. Each uses its own fixed appearance. The game starts its private host automatically and uses the same gameplay rules as multiplayer.
3. A fresh adventurer starts empty-handed. Get close to the bottom of a tree, hold **left click**, then press **E** near the fallen timber.
4. Open **I** to craft wooden planks, sticks, and a wooden pickaxe. Drag the pickaxe to any hotbar slot and select it and left-click a stone deposit. Use the stone to craft your next tools. Craft a wooden or stone sword if you're heading into combat.
5. Open **I → Land claim** in the wilderness when you're ready to build.

Solo worlds are saved per profile in `%LOCALAPPDATA%\LostshardStandalone\solo`. Multiplayer saves are separate. To start a new solo world, launch the preview with `--profile fresh` or another unused ASCII profile name.

Drag items between pack slots to move or swap them. Pack positions are saved with your profile. Select an item and click **Drop item** to drop one, or drag the stack onto that button. Press **E** to recover the bag within five minutes.

The desktop launcher writes each session to a dated folder in **Logs** inside the standalone game folder. Start with **launcher.log** for a startup failure and **game-errors.log** for a crash or an error while opening a solo or hosted world. Build output is saved separately for the client and server.

Order has a light-and-dark central stair, an elevated garden, and the original wall footprint and corner towers. The taller walls follow the wider outline of the same four-gate layout and retain the original blue ORDER lettering. Chaos has an underground refuge, a three-dimensional skull with lava spilling from both eyes, the Cake Tree, its original blackstone approach, and part of the original underground hall. Bunt and Marvin are on the main cavern floor. Follow the lit routes to either exit. Bunt's smithy and Marvin's magic shop use the existing workbench and vendor rules.

## Multiplayer playtest

Choose **Host Server** on the character screen to start a private LAN server. Use **Join my server** to enter. Other players on your network can use **Join with LAN invite** with the displayed address and invitation. The host profile has operator access. Type **/tp chaos** or **/tp order** in game, or use the town buttons under **Inventory → Operator**.

Operators include the owner of a solo world. Use **/give self feather 5**, **/give self arrows 12**, or **/give self cooked_fish 3** to supply a playtest.

To run a shop, stand on your claimed plot and open **V**. Choose an item, a quantity, and a price per unit. Your vendor can stock four kinds of goods alongside rune dust. Listed stock is held by the stall, and sales go to your bank while you’re offline.

Open **Inventory → Skills** and select a skill to see its perk at levels 0, 25, 50, 75, and 100. Combat skills share a point cap. Use the minus button beside a combat skill to free a point for training another one.

At Survivalism level 50, enter **/track creatures** to get the direction of nearby tracks. At 100, use **/track players** or **/track player name**. At Blacksmithy level 25, stand beside a town workbench and use **/salvage** with an equipped tool to dismantle it and recover materials. Use **/salvage armor** for iron armor in your pack.

Emberwisps sometimes drop a Gate Travel scroll. Learn it from the Spellbook, reach Magery level 40, and use **/cast gate 1** for the first saved mark. A successful cast takes 25 mana, one rune dust, and one stick. For ten seconds, anyone at either end can press **E** to cross.

The four selectable species use the supplied textured Meshy models. Use **F5** to see your character walk, jump, swim, and swing in third person. The creator displays the original meshes from `preview/Characters`. In the world, each species uses a reduced `play.obj` mesh with the same texture for procedural animation. The OBJ exports contain no skeleton. Guards and town vendors use lower-detail versions of the same models, with role gear and floating titles.

The hosted world keeps the same save as the separate standalone server. Return to **Host Server** and select **Stop server**, or close the game to stop hosting. The command-line server still works independently through **Start-Server.cmd**. For a second client on the same PC, launch with a separate profile from a PowerShell window in this folder.

```powershell
.\Start-Preview.cmd --profile rival
```

Use **Join with LAN invite** for the menu-hosted server and **Join local server** for a standalone host started without LAN mode. World files and profile identities are under Windows local app data.

| Input | Action |
|---|---|
| WASD, mouse | Move and look |
| Space, Left Shift, Left Ctrl | Jump or rise in deep water, sprint, and crouch |
| Left click, right click | Strike or use a tool, place a block or cast from a bound stick |
| Hold left click | Chop, mine, excavate with a pickaxe, or break a placed block in build mode |
| 1 through 9, mouse wheel | Select a hotbar slot |
| R, E | Dodge, interact, loot, or collect timber |
| I, B, L | Inventory, switch combat/build mode, plot borders for 10 seconds |
| G, C, H | Gather nearby branches or berries by hand, open crafting, eat berries |
| T, V, K | Marks and Recall, vendor, bank |
| N, J, F, P | Clan menu, clan chat and Rally, claim hill, meadow sparring |
| M | Open World, Order, and Chaos maps. Select a landmark to set a waypoint |
| Enter, / | Open public chat or open the same input with a slash for commands |
| F2, F5, Esc | Toggle starter hints, switch camera, close a panel or open the game menu |
| F3 | Show or hide X, Y, and Z world coordinates |
| Q, Ctrl+Q | Drop one selected item or the whole stack. Press E near the dropped bag to pick it up |

### Private LAN playtest

On the host PC, run:

```powershell
.\Start-Server.cmd --lan
```

The server prints its private IPv4 addresses and a new invitation. Give the address on the shared network and the invitation to your testers. Each tester runs the Windows client, selects **Join with LAN invite**, and enters both values. The client checks the host certificate against the invitation before sending any profile or game data. A host restart creates a new invitation. World saves are independent of the invitation.

Use `--lan-address <private IPv4>` to bind only one interface. The game listens on TCP 26490. If Windows Firewall blocks the connection, allow the server only on the private network. The project does not change firewall rules.

### Inventory and settings

Press **I** to see your pack and crafting recipes together. Search recipes by name or filter by category. Drag between hotbar slots to swap them. Hover over an item for its name and quantity. Drag an item to a hotbar slot, or click an item and then a slot. Right-click a slot in the inventory to clear it. Crafting puts supplies in your pack. Drag a crafted tool into any available hotbar slot, then select it and left-click a tree or ore vein to gather. Press **F5** to cycle through first person, rear third person, and front third person.

Use **Solo Worlds** on the title screen to start a separate game with its own save and empty hotbar. **Play Solo** opens your original world.

Press **Esc → Help** during play for controls and a walkthrough of gathering, crafting, combat, spells, town services, and clans. The Escape menu also opens Settings, returns to the main menu, or quits. Settings include mouse sensitivity, field of view, effects volume, invert Y, control hints, shorter view distance, smooth edges, an FPS and frame-time display, and sprint and crouch bindings. Hotbar bindings, appearance, and settings are saved per desktop profile.

Craft **a bow and arrows** and left-click to shoot. Equip **a fishing rod** and right-click at open river water, then right-click again when the float dips. **Hold crouch and press E** while aiming at a hare or hen with berries selected to tame it. The Skills screen shows progress and lets you release a companion.

### Survival and construction

Punch a trunk to get timber. Turn timber into planks, convert some planks into sticks, then craft a wooden pickaxe, axe, or sword. Hold left click with a pickaxe to mine a deposit. Deposits take repeated strikes. Harder ore takes more work, and better picks chip faster. A wooden pickaxe mines stone. Stone tools let you gather faster, and a stone pickaxe mines copper. Either town workbench can turn copper and a stick into a copper pickaxe for mining iron. Axes cut faster than hands, and close axe swings make deeper cuts. Cut the base to bring down the whole tree, or cut higher to drop only the top. Press **E** near the fallen timber to collect it. Trees block movement and sight while standing and recover after 90 seconds. Rocks, berries, and other gathering nodes recover after 45 seconds. The forest and nodes start fresh on restart. Materials, crafted tools, and gathering skills persist.

Berries restore health and stamina. Hunt wildlife to earn the first gold and spell reagents.

Select a block and right-click to build on unclaimed land or on a plot where you have permission. Anyone can edit structures on unclaimed land. Craft wooden doors from planks, place one on a floor with two clear cells above it, and aim at it and press **E** to open or close it. On a claimed plot, door controls follow building permissions. Left-click to remove a placed block or dig exposed terrain with a pick. Terrain and placed-block edits persist. Hub and event structures are protected public land. River foundations cannot be excavated. Claim a 13-by-13 block plot through **I → Land claim**. In first person, the placement outline shows where the selected block will go. A red outline means the location is protected or you are out of that material. A plot owner can grant a trusted builder access. Rivals can walk through openings and fight on plots, while protected block edits require permission.

### Magic and trade

Press **/** to type **/cast Teleport**, **/cast Firebolt**, **/cast Mark**, **/cast Recall**, or **/cast Mend** after learning it. Select a gathered stick in the hotbar, type **/bind Teleport** or another spell name, and right-click to cast it from that stick. **/spells** lists available commands. Teleport uses 10 mana and one feather and reaches up to 24 world units (32 building cells). Aim at a surface or cast into open air to move toward the farthest safe landing in that direction. Firebolt uses mana and embers. Press **T** to save up to three marks. Recall takes 1.75 seconds. Movement and hits can interrupt the cast. A successful Recall costs 25 mana and one rune dust. A plot owner can spend 20 bank gold to purge outsider marks. The server verifies landing space and charges only on success. Marks, rune dust, and bank balances persist.

Press **V** on your plot to list rune dust, choose a price, or take back unsold stock. Visitors can buy near a stocked stall. Proceeds go to the seller's bank even while they are offline. Visit the Order reagent hall or Marvin’s magic shop in Chaos for rune dust.

### Settlements, law, and wildlife

Lawful players enter in the **Order Welcome Hall**. Take the timber stairs to the streets. Two spiral stairways lead to a walkable, tree-lined garden supported by eight stone pillars. The light stair starts on the north side and the dark stair starts on the south side. The bank is west of the plaza. The reagent hall, equipment vendor, and Stewie’s stew shop are on the southern market row. **Chaos** is an underground refuge for criminals and outlaws. Look for the bank, forge, shrine, and two surface routes. Walk through the Skull Gate or Back Passage, or press **E** at either marked threshold. Walk to the smithy and magic shop on the main cavern floor. Enter either bank hall and press **E** at its counter or **K** near the banker to transfer gold or open your personal bank chest. At a counter, **/chest** opens your item vault directly. On open-world defeat, your carried gold, crafting materials, tools, and stored reagents go into a satchel at the defeat site. Anyone who reaches it can recover the contents with **E**. Crafted swords and the iron brigandine go into the satchel with your tools. Learned spells, skills, and banked gold stay with you. Practice duels keep your belongings. Dropped satchels persist across server restarts.

Attacking a lawful player flags you for five minutes. Five unlawful kills make you an outlaw. Order guards punish flagged players within reach. Lawful players can use **/guards** inside the original Order claim. Use **E** at the Ashwatch shrine to atone after 45 seconds without a new offense. Players can opt into mutual sparring in the meadow without criminal penalties. Murder counts and criminal flags persist across restarts. Swordsmanship, Magery, and Brawling persist across reconnects and server restarts. Train them by landing sword hits, completing supported magic casts, and landing punches. They share a 24-point cap and each tops out at 20. Through **I → Skills**, you can lower a combat skill to make room to train the other and see your mining and woodcutting totals.

Craft a **Storage chest** with eight wooden planks. Place it from the hotbar, then aim at it and press **E**. Click or drag to transfer one item. Hold **Shift** to transfer five. An unlocked chest can be looted by anyone who reaches it. The plot owner can lock it so access follows the plot's permissions. Empty it before removing it.

Open **I → Spellbook** or use **/spellbook** for spell costs and bindings. Fieldhens can drop a Light scroll. Learn it, mine coal with a wooden pickaxe or better, then use **/cast Light** or **/bind Light** with a stick selected. Light follows the caster for ten seconds and uses five mana and one coal.

Craft a **Campfire** from two wooden planks and three stone. Put it on the ground, aim at it and press **E** to cook raw meat from hunting. Right-click with cooked meat selected to recover health and stamina.

Hunt a Cragwolf for a **Screech** scroll. Learn it and cast with **/cast Screech** or bind it to a stick. Screech pushes away nearby creatures for ten seconds and spends 20 mana, one ember, and one rune dust.

Craft one **Iron brigandine** at a town workbench with four iron and two wooden planks. Equip or remove the complete outfit from **I**. It reduces physical damage by roughly 20%, with damage rounded to whole numbers. Magic damage is unaffected.

Briarbacks in the western woods lunge, Emberwisps beyond Chaos cast, and Cragwolves patrol the ridges and pounce. Meadow hares and Fieldhens flee. Fieldhens yield feathers. Players share creature health, windups, attacks, and drops. Press **E** beside a defeated creature to collect loot. Emberwisps yield a Mend scroll for players who still need it. Learn it from **I**, then use **/cast Mend** or bind it to a stick. It uses mana and a petal. Learned spells persist. Live wildlife and unclaimed creature loot reset with the server.

### Clans and Westwatch Hill

Press **N** to found a clan, invite a nearby unaffiliated player, or accept an invitation. A leader can designate their current plot as clan headquarters so all members can build there. Clan membership and headquarters persist. Press **J** to open the private clan channel and select an online clanmate for Rally. Rally costs 35 mana and two rune dust on success. Hold still for 2.35 seconds. Hits cancel the cast, and the server checks your clanmate and landing position again before charging. You can turn incoming Rally off for the session. Chat history resets with the server.

Westwatch Hill is around **X -40, Z -21**. Press **F** in its stone circle to begin a claim. A claimant must stay alive and inside the circle for 200 seconds. A different member can take the next round. Three consecutive claims earn extra hunt gold for ten minutes. A completed rival claim or a 45-second gap breaks the streak. The active event resets on restart. Earned bonuses persist until their timer expires.

### Operator controls

On the server PC, start the named preview profile once to create its identity. Then start the server with an explicit operator profile.

```powershell
.\Start-Server.cmd --operator default
```

The operator can use **I → Operator** or open commands with **/**. Use `/players` for online names and ID prefixes, `/give self planks 20` to grant supplies, `/tp self X Y Z` to teleport to clear footing, and `/gamemode creative` or `/gamemode survival`. Replace `self` to target an online player with give or teleport. Creative lets the operator fly with jump and crouch and place blocks without spending inventory. Plot permissions also apply in creative.
