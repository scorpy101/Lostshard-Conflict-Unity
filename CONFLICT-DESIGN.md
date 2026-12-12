# Lostshard: Conflict

## What players risk

Everyone starts lawful. A lawful player can hunt, defend against aggression, pursue wanted murderers, and join mixed-alignment clans. A murderer can still hunt, and can choose to prey on travelers, contest loot, and fight other reds. Alignment has consequences for the individual. Clan members can work together to recover loot, pursue bounties, or hold a hill for consecutive claims.

Adventurers come home with something worth spending, selling, or defending. Gold can buy gear, expand a claim, or stock a shop. Protected plot walls hold, and an intruder needs a real way in. A public portal saves a trip but exposes wanted players to local guard calls. A long road offers a way around. Survivalism should offer recent local clues while leaving distant bases difficult to find.

## What the world looks like

Keep Order's ring and Chaos's skull entrance recognizable. Give every new world a seed and a border. Set the broad terrain and choose major settlements, viable road connections, crossings, distant towns, veins, and ruin sites. Vary the location of valuable finds. Keep the wilderness smooth and organic, with shaped rocks, full trees, lit villages, and places that draw the eye off the road. Placed construction pieces use a grid, including slope, arch, and window shapes.

Both capitals sell glass, stone, timber, and other basics. Region-specific finishes can hint at a plot's owner. Trade and stolen supplies let a builder mix styles. Mining lets players find useful veins and special materials for builders and smiths along adventure routes. Fishing supplies food and trade. Hunts, bounties, ruins, and contested events supply the stronger gold and loot rewards. Town smiths sell dependable gear upgrades.

Keep Ragdoll, Flame Skull, Lizard, and Ghost. Give each characteristic movement while keeping the same hitbox and action timing. Lawful characters can look relaxed, criminals neutral, and murderers more severe, with expressions subtle enough to read up close.

## Build and test in stages

The current Conflict client is an exploration and construction preview. The locomotion pass ties the stride to distance traveled, turns the character into movement, blends stops, and gives the Ghost a quieter drift. The supplied meshes still need production rigs, foot placement on slopes, and readable attack, casting, and hit reactions.

For the next gameplay slice, connect one generated region to the existing server rules. Start lawful, leave Order for a PvE encounter, take loot home, and spend it on a gear or plot upgrade. Then verify that a wanted player creates a meaningful PvP decision on the same route. Use the reference image to prioritize one finished outdoor scene with layered foliage, authored terrain and buildings, and lighting that holds up while the camera moves.

1. Compare seed routes in the offline art and world-generation prototype. Cross the creek bridge, check the remote hamlet off the fork, find a sample, take the portal, and build a small homestead.
2. Extend the offline homestead into server-side generation, persistent worlds, freely placed claims, and structure collision. Preserve older worlds in their original format.
3. Place working capital services and bring the existing survival, PvE, guard, alignment, and clan systems into the new world. Give the crossing an actual guard response and keep the road open.
4. Measure cold travel, return travel, portal arrival, and multiple players moving apart. Revisit the renderer only if the WPF viewport can't deliver the scene within the chosen frame-time budget.
