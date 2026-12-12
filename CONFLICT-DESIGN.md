# Lostshard: Conflict

## What players risk

Everyone starts lawful. A lawful player can hunt, defend against aggression, pursue wanted murderers, and join mixed-alignment clans. A murderer can still hunt, and can choose to prey on travelers, contest loot, and fight other reds. Alignment has consequences for the individual. Clan members can work together to recover loot, pursue bounties, or hold a hill for consecutive claims.

Adventurers come home with something worth spending, selling, or defending. Gold can buy gear, expand a claim, or stock a shop. Protected plot walls hold, and an intruder needs a real way in. A public portal saves a trip but exposes wanted players to local guard calls. A long road offers a way around. Survivalism should offer recent local clues while leaving distant bases difficult to find.

## What the world looks like

Keep Order's ring and Chaos's skull entrance recognizable. Give every new world a seed and a border. Set the broad terrain and choose major settlements, viable road connections, crossings, distant towns, veins, and ruin sites. Vary the location of valuable finds. Keep the wilderness smooth and organic, with shaped rocks, full trees, lit villages, and places that draw the eye off the road. Placed construction pieces use a grid, including slope, arch, and window shapes.

Both capitals sell glass, stone, timber, and other basics. Region-specific finishes can hint at a plot's owner. Trade and stolen supplies let a builder mix styles. Mining lets players find useful veins and special materials for builders and smiths along adventure routes. Fishing supplies food and trade. Hunts, bounties, ruins, and contested events supply the stronger gold and loot rewards. Town smiths sell dependable gear upgrades.

Keep Ragdoll, Flame Skull, Lizard, and Ghost. Give each characteristic movement while keeping the same hitbox and action timing. Lawful characters can look relaxed, criminals neutral, and murderers more severe, with expressions subtle enough to read up close.

## Renderer direction

The current WPF 3D viewport is a gameplay prototype. It produces the current low-detail art and has reached its visual limit for the supplied reference. Do not present its scene as the intended finished look. Keep gameplay and world rules in reusable C# assemblies, then move the Conflict client to a custom low-level graphics renderer without a premade game engine. The production path needs imported skinned character meshes, animated flame geometry with genuine alpha blending, soft lighting and shadows, foliage instancing, and chunk meshes with distance-based detail. Reuse the existing OBJ textures and pure C# encounter/world rules where they fit. Validate one Order-to-ruin-to-home vertical slice on the new renderer before promoting it to the desktop shortcut.

## Build and test in stages

The first offline expedition connects a Cragwolf fight at Wayside Ruin to an iron sword purchase at Order. A lunge has a visible windup, and the attack checks whether the player is still in its path. Loot must be recovered by hand and carried to town. If the player falls while carrying gold, the pouch stays at the death location and can be recovered on a return trip. Progress is saved per seed. The encounter rules live in the shared protocol project so a future host can run the same rules.

This is an early offline slice, not the complete game. Its current playable loop is one seeded wilderness route, a dodgable wolf encounter, recoverable loot, and a persistent weapon purchase. It does not yet provide authoritative generated-world multiplayer, a full Order or Chaos town experience, clans, criminal alignment drift, a complete skills and spell loop, or the full PvE roster. Those systems must be implemented and played together before the desktop shortcut is presented as the finished game.

Next, connect the expedition and plot systems to the existing authoritative server and verify lawful defense against a wanted player on the same route. The supplied character meshes still need production rigs, foot placement on slopes, and distinct attack, casting, and hit reactions. Keep the next art pass focused on the road from the village to Wayside Ruin, with layered foliage and lighting that holds up while the camera moves.

1. Compare seed routes in the offline art and world-generation prototype. Cross the creek bridge, check the remote hamlet off the fork, find a sample, take the portal, and build a small homestead.
2. Extend the offline homestead into server-side generation, persistent worlds, freely placed claims, and structure collision. Preserve older worlds in their original format.
3. Build a first complete solo loop: town contracts, repeatable regional creatures, gold and recoverable death pouches, equipment progression, and a saved homestead. Add representative Order and Chaos services and their travel risks.
4. Bring lawful defense, alignment consequences, mixed clans, and a contested event into that same playable loop. Then move world state and combat authority to the server and verify two clients on different seeded routes.
5. Replace the desktop shortcut only after the title-to-world-to-combat-to-reward-to-home loop works in the published build and saved worlds reopen successfully. Measure cold travel, return travel, portal arrival, and multiple players moving apart. Revisit the renderer only if the WPF viewport can't deliver the scene within the chosen frame-time budget.
