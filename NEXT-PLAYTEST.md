# Lostshard playtest handoff

The standalone C#/.NET 10 client and server are in this folder. The Minecraft server lives in a separate folder. Use a temporary save and a separate port for automated playtests.

## Run the current build

1. Open the **Lostshard** desktop shortcut or `Launch-Lostshard.vbs`. Check the newest folder under `Logs` for startup details. Use `Start-Preview.cmd` for live terminal output.
2. Select **Play Solo** for the normal game and its own save, or **Host Server** and **Join my server** for a private LAN game. `Start-Server.cmd` remains available for a separate dedicated server.
3. Use an unused profile name to test a fresh adventurer. For example, run `.\Start-Preview.cmd --profile new-playtest`. Existing profiles retain their saved items.
4. To enable the operator menu on the host, open that preview profile once and start the server with `.\Start-Server.cmd --operator default` or substitute the chosen profile name.

See [README.md](README.md) for controls, [DESIGN.md](DESIGN.md) for the broader design, and [CODE-GUIDE.md](CODE-GUIDE.md) for working on the code yourself.

The December 7 package passed a fresh solo launch, claiming and building, and reopening the save with progress intact. The desktop shortcut also opened the game and exited cleanly. The hosted smoke test admitted a guest, checked guest permissions and all three camera views, and reached Chaos. The hosted Order bank step still needs investigation. Its coordinate teleport was rejected as unsafe. Start the next check by walking in from the plaza with a real hosted client and verifying that the server recognizes the customer at the counter.

## Current playtest

- Use protocol 45 on both the client and server. The sky follows the server's 20-minute cycle. Wildlife is distributed across the map, with additional monsters outside towns at night.
- Solo and multiplayer both require a player name tied to the profile identity. A name can change after 30 days.
- All ten original skill names are trainable in the standalone build. Craft a bow and arrows for Archery. Craft a rod and reel in a river catch for Fishing. Crouch and offer berries to a hare or hen for Taming. Blacksmithy trains through equipment crafting and Survivalism through campfires and cooking. Further tuning and the original tier perks are open.
- Select a skill to see its 0–100 level milestones. Swordsmanship can cause a short nonlethal bleed, Brawling can stun, and Archery can pierce armor or knock a player onto clear footing. Mining and Lumberjacking can award an extra resource. Tier rates, fist trajectory, and the menu have playtest checks.
- Survivalism unlocks creature tracking at level 50 and player tracking at level 100. Blacksmithy level 25 unlocks salvage at a town workbench. Test salvage of an equipped stone sword and tracking from the Survivalism pane with `tools\Capture.ps1 -SkillPractice`.
- Learn Gate Travel from an Emberwisp scroll, reach Magery level 40, and cast `/cast gate 1` to open a two-way portal to a mark. The spell waits two seconds, uses 25 mana plus rune dust and a stick, and stays open for ten seconds. The gate capture covers learning and binding, movement interruption, crossing both ways as a guest, and expiry.
- **Esc → Help** documents movement, both mouse buttons, crafting, building, spells, town services, and the new activities. Pack, hotbar, chest, and vault drags use an in-game icon and highlight valid destinations. Click-to-assign still works.
- Pack stacks can be moved and swapped. The layout saves per profile. Select an item and click **Drop item** or press **Q** to drop one. Drag onto the button or use **Ctrl+Q** to drop a stack. **E** recovers the bag. Solo owners and multiplayer operators can use `/give self feather 5`, `/give self arrows 12`, or other item names.
- The inventory fits the game window. Use page buttons for longer packs and recipe lists, and tabs for each section of Help. The four species are direct choices in the creator.
- The home screen uses the original spiral artwork, a glowing geometric wordmark, and a live 3D character display. Drag over the character display to rotate it. The standalone client bundles Comfortaa for menus, HUD, and signs.
- The client and server use the same triangulated ground heights. River tests cover the bridge deck and swimming across both banks. Chaos tests sample the cavern floor and traverse both exits in both directions.
- **M** opens map views for the world, Order, and Chaos. Select a numbered landmark to set a waypoint with heading and distance. The atlas playtest walks all four Order gateways in both directions and checks three walking lanes per gate. A tree was moved clear of the north approach.
- Hold the left mouse button with a pickaxe to excavate. In build mode, hold it on placed blocks to break them. Better picks speed up stone, and better axes speed up timber. Creative mode still breaks immediately. Both excavation and chest storage have playtests.
- A changed placed block rebuilds its own mesh chunk and any touched border. Unchanged snapshots reuse their meshes, and nearby forest detail is cached as you move. The river has animated glints at normal view distance. Shorter view distance skips the extra water effect.
- Plot vendors can sell four additional goods at owner-set prices. Offerings and bank proceeds persist through restart. The offline vendor playtest lists two kinds of stock, rejects a stale price, and checks both balances after purchase.

- The creator displays the supplied Meshy exports for Ragdoll, Flame Skull, Lizard, and Ghost. In the world, each mesh uses a texture-preserving 12,500-triangle version with procedural motion in the existing player animation system. Older profiles retain their species.
- Guards, merchants, and tellers use reduced versions of the four selected player models. Iron pieces distinguish guards and a colored clasp with a gold pin distinguishes merchants. Species taunts remain for a later playtest.
- Combat, gathering, excavation, and Teleport use the same standing or crouched viewpoint as the client. Earlier ZIP checkpoints are in `Checkpoints/`. Current source is tracked at [Lostshard-Game](https://github.com/scorpy101/Lostshard-Game).
- Teleport reaches up to 24 units and finds a safe landing when aimed into open air. Press **F3** to show XYZ. The right fist lifts at the right edge, sweeps down toward the center, and recovers at the edge. Bank tellers show **[Banker]**, and freestanding signs have a readable rear face.

## Current Order and Chaos work

- Stone and wood swords use a wind-up followed by a top-down cut in first and third person. Both spiral stairs have closed tread undersides and solid visible approach rails. Removed duplicate decorative collision near the fountain and separated the garden and bridge floor surfaces. The crown playtest checks both edges of every tread as well as the complete climb and return. Preview: `lostshard-spiral-floor-and-sword.gif`.

- Backed the freestanding signs with solid wood boards and removed the exposed braces. The original stone street lanterns remain. The Order bank now has a single wide entrance based on its open front in the Minecraft region. Trees are clear of the bank frontage and guards stand outside the two jambs. The longhouse and both market buildings have enclosed roofs, ground-level doors, walkable stairs, and usable upper floors.
- Repaired the Chaos routes with visible stair surfaces in both directions, protected side edges, warmer stair lighting, and supported landings. The Skull Gate shortcut drops players at the far end of the surface landing. Both continuous routes and either shortcut direction are checked by the isolated underworld playtest.
- **Enter** opens public chat. **/** opens the same panel with the slash already typed. A two-client test sent and read a public chat message without exposing clan history.


- Two independent spiral stairs reach the upper garden. The north approach leads to the warm stone stair and the south approach leads to the dark stone stair. Each climbs three full turns and has its own upper landing. The crown QA walks both stairs in both directions and completes the garden circuit. Preview: `lostshard-light-and-dark-stairways.gif`.

- Expanded the existing perimeter 32% east to west and 22% north to south, for approximately 61% more area inside. The four original gates, blue lettering, and tower layout follow the larger footprint. The bank, Welcome Hall, market, guard posts, and parks spread out around the garden, where the stair and proportions are the same.
- Lava pours from both Chaos skull eyes in wider streams. The two flows fan out on either side of the mouth with room to walk between them.
- Latest preview: `lostshard-wider-order-and-dual-lava.gif`.

## Previous landmark checkpoint

- Raised the stone courses of the existing Order perimeter and kept the original footprint, corner towers, and four gate locations. The main wall rises about 10.6 meters above the plaza. The original blue lapis ORDER lettering is preserved over all four entrances. The upper tower courses are shorter to keep the towers proportionate.
- The central stair uses obsidian and purple on the outer half, and warm glowstone colors on the inner half. The stairs retain the tested tread dimensions and rise. The approach, elevated ring, tree anchors, stone piers, and fountain follow the supplied source data.
- The Chaos skull now has a full cranium, eye sockets, jaw and teeth. Its mouth retains headroom for the real stair route. Lava spills from the right eye as you face the skull. The original rear passage remains a separate exit.


- The active Minecraft region supplied the stone support courses, glass lamp bands, central fountain and raised annulus. The upper floor sits at source Y 97 with sixteen tree anchors at Y 98. Eight piers stand in north, south, east and west pairs. The standalone version uses a spiral inside the structure and a short landing to reach the ring. Movement QA runs from the plaza up the spiral, around the full ring and back down.
- The active plot record puts the Order spawn at Minecraft `3815.012, 78, -2440.192`. The standalone spawn is in the corresponding upper Welcome Hall. Its timber entry stairs and lower map-room door are physically open. The church-like canopy at the bank uses the saved y=78 stone and glass pattern above Jones, Schmidt and Mike. Main-town paving uses the original street grid.
- The active Citizens save supplies 24 guard posts and the names and locations of the four southern merchants. **/guards** works for lawful players in Order. The server saves the criminal flag and murder count. A new server starts a fresh five-minute criminal timer for a saved offender, as the original does. The law capture checked guard calls, retaliation boundaries, and state after restart.
- David and Harry sell the standalone reagent equivalents, Chuck sells a stone sword and full iron brigandine, and Stewie sells mushroom stew. The market uses the original five-gold reagent and ten-gold feather rates. Stewie's stew costs four gold. Use **E** or **/vendor list** at the counters. All trades update the same server save and wallet.
- This earlier Order milestone introduced wire protocol 36. Use **Play Solo** or **Solo Worlds** from the title screen.
- Current previews are `lostshard-original-walls-and-right-eye.gif`, `lostshard-order-colored-stair.gif`, and `lostshard-chaos-right-eye-and-passages.gif`. Separate captures cover the market row and guard law. The reproducible extractor is `tools/ExtractLandmarks.py` and only reads the source region files. The active Minecraft server files, including Citizens and plot records, stay in their existing folder.

The Windows Release client and server built without warnings. Isolated regressions passed for the four gates, the garden climb and descent, both Chaos passages, market purchases, the guard law, multiplayer storage, and excavation. The dig check starts its own disposable server so it can run without a live world. Flat ground with identical coloring now shares terrain faces. Repeat the live FPS sweep on this final build.

## Previous standalone checkpoint

- **Order** retains four walkable compass gates. An earlier version used two walkable circuits, structural piers, and a lookout. The central district has taller trees and roofs, and three outer wards extend the town roads to new walkable buildings. The timber hall and Willowbank cabin have open doors and interior furniture.
- **Order Bank** is an open-front hall with Jones, Schmidt, and Mike at separate stalls. The saved Citizens records supplied the names and original relative lineup. The standalone hall adapts the original open frontage and iron vault to the player scale. Both banks offer the same personal bank chest for materials and scrolls. **Chaos Bank** has Bruce and Wayne.
- **Chaos** is a 48 by 48 underground refuge with an atonement shrine, bank, forge, magic shop, Cake Tree, and vaulted room crossed by lava channels. The lava-framed Skull Gate and Back Passage are its two links to the surface. Both exits have walkable routes to the surface. **E** at either marked threshold is a shortcut. Bunt and Marvin are on the main refuge floor. Operators can use **/tp chaos** to go directly underground.
- An unused profile has empty hands, an empty pack and hotbar, and zero gold. Saved bindings only draw icons while the item is available. **Solo Worlds** adds named solo saves with separate hotbars. The original **Play Solo** save is still available. Inventory uses custom slots, recipe categories, and a search field. Drag an item onto the hotbar, move a slot onto another slot to swap, or drag it back into the pack to clear the shortcut.
- A campfire needs two planks and three stone. Place it, use **E** while aiming at it, and cook raw meat from a hunt. Select the cooked food in the hotbar and right-click when hurt. The solo playtest checked crafting, placement, cooking, saving, and healing after a creature strike.
- Cragwolves can teach **Screech** through a dropped scroll. Use **/cast screech** or bind it to a stick. Its ring drives nearby creatures off for ten seconds and consumes 20 mana, an ember, and one rune dust. The playtest checked the scroll, binding, reagent costs, cooldown, and creature retreat.
- That checkpoint used protocol 34. Restart the standalone client and server together after updating. Presence reuses a connection through a play session. The host test verified guest access and a simultaneous construction request.
- Settings offer **Shorter view distance**, **Smooth edges**, and **Show FPS and frame time**. Terrain builds off-thread, forests use simpler distant meshes, and Order walls and buildings load in sectors. Greedy meshing removed about 63% of triangles from the Order wall and district in the initial measurement. On the same 960 x 540 offscreen Order sweep, median frame time decreased from 298 ms originally to 162 ms now. The shorter view preset measured 132 ms. Live game-window FPS still needs a hardware measurement.
- Current phone captures include `lostshard-order-spiral-and-skull.gif`, `lostshard-chaos-underworld.gif`, `lostshard-bank-tellers.gif`, `lostshard-campfire-cooking.gif`, `lostshard-screech.gif`, `lostshard-inventory-solo-worlds.gif`, and `lostshard-personal-bank-chest.gif`.

## Saved and verified

- The main launcher now includes **Play Solo**. It runs the shared server simulation on a private loopback host, saves separately by profile, and shuts down with the client. The solo capture verified crafting, mining, land claims, and placed construction across host restarts. The host refused a second player's identity.
- The supplied image is embedded as `preview/Lostshard.ico` and used by the Lostshard desktop shortcut. Invoking the actual shortcut opened a Lostshard window.

- The Windows Release client and server build with zero warnings. Reopen the launcher for the new client and restart the dedicated server if using multiplayer. The host-menu checkpoint used wire protocol 29. Restart both programs together after updating.
- Fixed the Windows launch crash from loading a saved character using the fifth skin tone. Verified the real `Start-Preview.cmd` with an isolated profile set to Deep and observed a Lostshard window. Existing saved appearances were preserved.
- Ore requires repeated server-side pickaxe strikes. Holding left click repeats swings. Deposit hardness and pick tier determine how many strikes are needed. Verified that a wooden pick takes three hits to mine stone and that the first two hits grant no ore or Mining experience. The clip is `lostshard-repeated-ore-mining.gif`.
- An empty profile starts without equipment, supplies, gold, or reagents. Legacy profiles without a survival inventory now use the empty fallback.
- The excavation capture and floor-edge regression passed. Remaining neighboring blocks support overlapping feet, and a player can still descend an excavated shaft.
- Axes and pickaxes can strike wildlife. Both strikes landed in the scripted encounter. A separate server test confirmed axe damage against another player, and the final wildlife capture completed a hunt and used its earned spell reagents.
- The server rejected unauthorized operator grants. An authorized host could grant an item to another player, teleport that player to clear coordinates, switch creative mode on and off, and place a block without spending inventory.
- The guards sent a criminal to the existing Ashwatch refuge, now presented as **Chaos**.
- Sprint defaults to Left Shift and crouch to Left Ctrl. Settings save both bindings. Inventory has recipe search, category filters, and drag-to-swap hotbar slots. The compact HUD uses colored health, mana, stamina, and balances. Skills, Clan, Plot, and Operator details are available in menus. The owner's boundary can be shown for ten seconds.
- Human, Skeleton, Goblin, and Vampire appearances are cosmetic. This build has shorter, wider proportions, a smaller Briarback, and a warm-key/cool-fill lighting pass.

- Two clients alternated strikes on one deposit. Concurrent final strikes produced one ore and experience payout. Stone picks passed copper deposits and copper picks passed iron, with tier checks on insufficient picks.
- The original Order spirals, surrounding wall and corner towers, and the Chaos blackstone and glass approach were extracted from the original world's files. Verified that the Order gate admits a player and that each sample offers physical support. The southern portcullis is held open for regular play.
- The four species use a rounded, top-heavy silhouette, separate animated feet, and species-specific features. Fieldhens flee without attacking. Cragwolves wind up and lunge. Server-confirmed hits show a reticle flash and sound. Wildlife recoils, staggers and emits impact particles. Player damage gives a fading red edge flash and distinct sound.

- The character can cross the river and climb out from either direction. Space raises you in deep water. A swimming stroke animates in third person and is visible to other clients.

- Bunt's smithy and Marvin's shop now open onto the main cavern. Walk to the Skull Gate or Back Passage, or press **E** at either marked threshold.
- The iron brigandine is one craftable outfit. The solo capture verified material consumption, equipping, persistence across a host restart, 19 damage from a Briarback's normal 24 damage strike, and unequipping.

- Light uses coal and five mana. Verified learning from a scroll, mining coal, teaching a stick the spell, maintaining a ten-second aura, and declining early recasts. Firebolt now extinguishes in the river, verified against an isolated Release server.
- Chests support materials and reagents. A two-client test verified unlocked looting, locked access, blocked reach through a wall, persisted contents after restart, and removal of an empty chest. Full equipment storage and scroll trading are future work.
- The Order district reuses frozen meshes when loaded again. The local Release check measured 246 ms to construct the district and about 0.001 ms per cached lookup. This measures model preparation. The client also retains twelve off-screen terrain chunks and invalidates retained meshes when digging changes them. Verified reuse and invalidation in the excavation capture.

The phone preview is `lostshard-latest-playtest.gif`. Individual verified previews include `lostshard-claimed-storage.gif`, `lostshard-light-spell.gif`, `lostshard-iron-brigandine.gif`, `lostshard-chaos-old-hall.gif`, `lostshard-solo-current.gif`, `lostshard-rounded-adventurers.gif`, `lostshard-combat-impact.gif`, `lostshard-swimming.gif`, and `lostshard-order-perimeter.gif`.

## Resume here

1. **Expand the populated wards.** Keep testing routes from every Order gate to the plaza and town services. Add civilian traffic and interactable markets in the outer wards. Capture longer walking tours as those services become playable.
2. **Refine the Chaos interiors.** Compare the active plot spawn near source `431.55, 29.62, 76.18` with the standalone bank, forge, Cake Tree square and Old Hall. Detail the connected routes and keep checking both full-length stair tunnels and their interaction shortcuts.
3. **Continue spell and survival parity.** Expand the original spell roster and scroll trade, add more region-specific mobs and loot, and continue improving collisions, animation, and sound through live playtests.
