# Lostshard: Conflict

## What players risk

Everyone starts lawful. A lawful player can hunt, defend against aggression, pursue wanted murderers, and join mixed-alignment clans. A murderer can still hunt, and can choose to prey on travelers, contest loot, and fight other reds. Alignment has consequences for the individual. Clan members can work together to recover loot, pursue bounties, or hold a hill for consecutive claims.

Adventurers come home with something worth spending, selling, or defending. Gold can buy gear, expand a claim, or stock a shop. Protected plot walls hold, and an intruder needs a real way in. A public portal saves a trip but exposes wanted players to local guard calls. A long road offers a way around. Survivalism should offer recent local clues while leaving distant bases difficult to find.

## What the world looks like

Conflict builds on the earlier rough draft rather than starting over: preserve the identity of Order and Chaos, including Order's spiral and services, Chaos's skull and lava, guards, vendors, bankers, and the routes between them. The major change is the art direction and the play loop around lawful risk, criminal choices, loot, and homesteads. Keep Order's ring and Chaos's skull entrance recognizable. Give every new world a seed and a border. Set the broad terrain and choose major settlements, viable road connections, crossings, distant towns, veins, and ruin sites. Vary the location of valuable finds. Keep the wilderness smooth and organic, with shaped rocks, full trees, lit villages, and places that draw the eye off the road. Placed construction pieces use a grid, including slope, arch, and window shapes.

Both capitals sell glass, stone, timber, and other basics. Region-specific finishes can hint at a plot's owner. Trade and stolen supplies let a builder mix styles. Mining lets players find useful veins and special materials for builders and smiths along adventure routes. Fishing supplies food and trade. Hunts, bounties, ruins, and contested events supply the stronger gold and loot rewards. Town smiths sell dependable gear upgrades.

Keep Ragdoll, Flame Skull, Lizard, and Ghost. Give each characteristic movement while keeping the same hitbox and action timing. Do not make every species cheerful or smiling: lawful characters may look calm or gently warm, criminals neutral and unreadable, and murderers more severe, with expressions subtle enough to read up close. Preserve the Ghost's existing translucent, skull-like ghost silhouette and face; only make small refinements that retain its current identity. Species design should follow the supplied four-character reference, while alignment changes expression and bearing rather than replacing the species model.

## Renderer direction

The playable product is the WPF 3D client: it has seeded world travel, building, species, NPCs, and a working hunt encounter. The separate `engine/` client is an art and low-level renderer experiment using C#/.NET, Silk.NET bindings, and OpenGL without a premade game engine; its scenic gallery is not itself game progress. Keep prioritizing playable systems and the art direction inside the working client while the custom renderer is brought up to feature parity. The current game loop starts with a repeatable Order hunt contract, a dodgeable Cragwolf fight at Wayside Ruin, a recoverable bounty, and a persistent iron-sword purchase. That is a foundation, not the full Lostshard game: multiple regional creatures, lawful-versus-criminal player conflict, wider skills and spells, larger settlements, and the reference-level art remain to be built and integrated.

## Build and test in stages

The first offline expedition connects an Order hunt contract to a Cragwolf fight at Wayside Ruin and an iron-sword purchase back in Order. A lunge has a visible windup, and the attack checks whether the player is still in its path. The bounty must be recovered by hand and carried to town. A defeated Cragwolf leaves its own recoverable loot pile. If the player falls, carried gold, building supplies, and the equipped iron sword stay together in a pile at the death location; each death creates a separate saved pile, so a later death does not erase an earlier one. Progress is saved per seed. The encounter rules live in the shared protocol project so a future host can run the same rules.

This is an early offline slice, not the complete game. Its current playable loop is one seeded wilderness route, a dodgable wolf encounter, recoverable loot, and a persistent weapon purchase. It does not yet provide authoritative generated-world multiplayer, a full Order or Chaos town experience, clans, criminal alignment drift, a complete skills and spell loop, or the full PvE roster. Those systems must be implemented and played together before the desktop shortcut is presented as the finished game.

Next, connect the expedition and plot systems to the existing authoritative server and verify lawful defense against a wanted player on the same route. The supplied character meshes still need production rigs, foot placement on slopes, and distinct attack, casting, and hit reactions. Keep the next art pass focused on the road from the village to Wayside Ruin, with layered foliage and lighting that holds up while the camera moves.

1. Compare seed routes in the offline art and world-generation prototype. Cross the creek bridge, check the remote hamlet off the fork, find a sample, take the portal, and build a small homestead.
2. Extend the offline homestead into server-side generation, persistent worlds, freely placed claims, and structure collision. Preserve older worlds in their original format.
3. Build a first complete solo loop: town contracts, repeatable regional creatures, gold and recoverable death pouches, equipment progression, and a saved homestead. Add representative Order and Chaos services and their travel risks.
4. Bring lawful defense, alignment consequences, mixed clans, and a contested event into that same playable loop. Then move world state and combat authority to the server and verify two clients on different seeded routes.
5. Replace the desktop shortcut only after the custom renderer runs the title-to-world-to-combat-to-reward-to-home loop in a published build and saved worlds reopen successfully. Measure cold travel, return travel, portal arrival, and multiple players moving apart. Keep the WPF playtest available as a fallback until then.
