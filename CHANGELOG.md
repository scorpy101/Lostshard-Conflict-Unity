# Lostshard - Conflict changelog

`+` Added, `~` Changed or fixed, `-` Removed.

## Unreleased

## Playtest-2026-12-13_00-50-51.548

- `~` Play Solo generates a seeded world on a fresh profile. Existing worlds reopen with their saved layout.

## Playtest-2026-12-13_00-50-19.631

- `+` The game now ships with a changelog, including changes since the previous build.

## December 13, 2026 · Creature loot · 2e60f38

- `+` Creature loot appears as a small pile of individual items, with a brief tumble and ground shadows.
- `-` Removed the generic sack model for creature drops.

## December 12, 2026 · Wilderness trails · 56c106e

- `+` Dirt trails connect seeded ruins to existing routes near Order and Chaos. They appear on the world map.
- `~` Added ivy and filled the gaps in ruin masonry.

## December 12, 2026 · Seeded ruins · d85db29

- `+` New worlds save a seed and generate ruin sites and regional wildlife. Ruins have map waypoints, solid walls, and claim protection.
- `~` Updated the network protocol to send the generation settings. Earlier saves without a seed retain their original layout.

## December 12, 2026 · Order hunt contract · 70292b9

- `+` Chuck offers a repeatable Briarback contract. Recover the loot and return to him for payment.
- `+` Chuck and Marvin sell bundles of planks for carried gold.

## December 12, 2026 · Chaos highlands · e316855

- `+` Added basalt ridges, conifers, and scorched trees near Chaos.
- `~` The ground and daylight shift toward an ash and violet palette around the skull.

## December 12, 2026 · Chaos skull and lava · 3067e62

- `~` Rounded the skull's stone surface around the existing staircase and entrance.
- `+` Animated both lava falls and added warm light near the sockets.
- `-` Removed the stepped exterior mesh and static lava bands.

## December 12, 2026 · Distant terrain and sky · 85ed820

- `+` Distant terrain fills the view beyond the active detailed chunks.
- `~` Replaced the solid cloud meshes with soft-edged cloud layers.

## December 12, 2026 · Materials and species effects · a709775

- `+` Added trail and meadow textures, masonry detail, and local lighting from Flame Skull.
- `~` The playable client shows translucent Ghost and Flame Skull effects in character selection and third person.

## December 12, 2026 · Playable build package · 8ce9ee8

- `+` Added the design handoff and reference images.
- `~` Added branching trees, meadow detail, warmer daylight, and layered roof tiles. The published package now includes the solo server.

## December 12, 2026 · Playable launch and death drops · 1d009cd

- `~` A normal launch opens the full game menu, including inventory and spells. The limited exploration scene is available explicitly.
- `+` The expedition scene saves recoverable player death piles containing carried gold, building supplies, and the equipped sword.
