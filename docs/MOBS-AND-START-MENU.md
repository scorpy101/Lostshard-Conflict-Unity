# Mobs and start menu

## Latest population and hit feedback (phase 18)

The current matching client/server is `_codex_build/wildlife-feedback17/player` (keep its Server folder). Editor solo hosting and the optional launcher use this output. Reopen an existing world/server to regenerate denser wildlife; saves are retained.

On authored seed 317: 182 total spawns, including 126 available by day; goblins 12, rabbits 47, chickens 45, wolves 39 and zombies 39 (11 wolves and 11 zombies available by day). Rabbits/chickens also inhabit safe town meadow space; hostile mixed groups stay beyond protected approaches. Original spawns remain, with 56 additions using IDs 184-239. Guardians/companions keep their IDs. Snapshots show up to 24 within 64m.

Saved mob prefab colliders are rounded aim triggers, not solid obstacles. Shared server capsules, reach and obstruction checks authorize hits. All five mobs recoil and flash red for 0.26s, including the final hit, then return to original colors. Native animation sets and loot/respawn rules remain.

Player damage receives a short collision-checked push, shortened if needed on slopes/near obstacles, presented over 0.16s. A saved editable red overlay fades away over 0.30s; a small camera kick fades over 0.24s. The overlay does not block input, and FOV/aim settings are retained. Edit the scene's PlayerDamageFeedback/PlayerCameraRig controls, `UI/Combat/Damage feedback.prefab`, and saved five mob prefabs/materials; routine edits do not require rerunning integration tools.

Server population/hit/knockback/wire checks and scripted Unity red/capsule/real goblin/player damage checks pass. Windows playable-scene package and startup smoke checks pass; manual feel and two graphical-client review remain open. See phase 18 for evidence and limits. Earlier phase-13 build paths below are historical.

The playable scene is `Unity/Assets/Lostshard/Scenes/Lostshard Playtest.unity`. Phase 13 connects the Meshy mobs to existing authoritative wildlife and replaces the development name-only login with a saved cover screen.

## Start playing

- **Singleplayer:** create a named world or choose an existing one and press Play. Each world has separate saved progress on the current authored Lostshard map (seed 317). This is not a new random-map generator.
- **Multiplayer:** enter a server address and port, then Join Server. Default `127.0.0.1:26490` connects to the separate authored review server. Existing networking/TLS rules still apply; no Steam lobby/browser has been added.
- **Display name:** enter it once; successful connections remember it. The current server allows 3-16 ASCII letters/numbers/spaces/hyphens. If your existing profile has a locked registered name, the matching new server returns that name and the client reconnects with it automatically, without renaming your character or resetting the profile.
- **F10:** return to the title screen. The singleplayer server shuts down through its existing parent-input lifetime mechanism. Progress is saved by the existing authoritative systems; this is not a manual save button.

Singleplayer starts the existing server executable on a private ephemeral loopback port, so it can coexist with the review server on 26490. The Windows build requires the packaged `Server` folder and the existing .NET 10 runtime (`dotnet`). Keep the whole build folder together. In Unity, the helper finds `_codex_build/mob-integration13/server/Lostshard.Server.dll`.

Worlds are under `Application.persistentDataPath/Worlds/<world-id>` with `world-info.json` (menu name/seed) and `world.json` (server progress). On this machine the parent is `C:/Users/User/AppData/LocalLow/Lostshard/Lostshard Conflict Unity`. Test worlds instead use `MenuReview13Worlds` and the disposable `MenuReview13` identity. Original world saves were not migrated. Existing inventory/law/name cooldown rules remain server-authoritative.

Steam is not connected yet. The local profile GUID is separate from the remembered display name; future Steam identity integration must adapt that provider without using display names as account IDs.

## Editable menu objects

`04 Interface - screens / LoginCanvas / Lostshard cover screen - editable` contains the saved title, home/singleplayer/multiplayer pages, buttons, name/server inputs and world dropdown. Edit those objects in Edit mode. `LocalLoginView` references them; runtime refreshes values/options instead of rebuilding the authored interface. The old LoginPanel remains saved but inactive. Existing inventory UI and its drag/release behavior are preserved.

## Editable mob assets

| Existing wire kind | Current presentation | Saved folder |
| --- | --- | --- |
| 0 / Briarback | Goblin | `Assets/Lostshard/Characters/Mobs/Goblin` |
| 1 / Emberwisp | Zombie, now melee | `Assets/Lostshard/Characters/Mobs/Zombie` |
| 2 / MeadowHare | Rabbit | `Assets/Lostshard/Characters/Mobs/Rabbit` |
| 3 / Fieldhen | Chicken, temporary authored rig | `Assets/Lostshard/Characters/Mobs/Chicken` |
| 4 / Cragwolf | Wolf | `Assets/Lostshard/Characters/Mobs/Wolf` |

The old enum/wire IDs, spawns, health, saves, contracts and rewards are retained. Presentation names changed; the zombie uses a slow melee chase/windup rather than the old wisp ranged strike. The resources catalog `Assets/Lostshard/Resources/Mob catalog.asset` references the five saved prefabs. Original supplied files stay in `Unity/Mobs`; downloaded archives remain in ArtSource.

Each mob folder contains a saved prefab, URP material, Animator controller, editable `Clips` and an untouched imported `Source`. Goblin/zombie Avatars validate as Humanoid; animals/chicken use Generic. Runtime states follow server idle/movement/windup/strike, health drops, death and looting. Root motion stays disabled; client animation never authorizes damage. Dead targets disable their aim collider, hold a death pose, and disappear only on the existing server loot/visibility transition. Existing companion kinds also reuse this presentation.

The Meshy models use 10,000 triangles each. Chicken is a separate 7,998-triangle decimated copy of the supplied rooster with eight heuristic bones and authored idle/walk/run/hurt/death. Its Blender source is `ArtSource/Animations/TemporaryChicken/Chicken temporary rig.blend`; it is deliberately temporary. Wolf bite and animal hurt are temporary authored clips using their native bones. Attack contact timing and all automatic weights still need manual art/feel acceptance; no final production-quality skinning claim.

## Verification and limits

Scripted Unity tests exercised all six controller states on all five rigs, finite transforms, moving skinned gait vertices and idle scales/grounding. Live server tests verified goblin chase, hit recoil/animation, attack, death/collider disable and actual loot/removal, plus zombie melee damage/attack animation. Separate menu tests created a world, reopened its save, recovered the server-locked profile name, invoked the saved multiplayer Join button and returned through a real scene reload. These are scripted checks, not two-client/manual animation acceptance.

Evidence and captures: `_codex_build/mob-integration13`. Latest build/regression status is in phase 13 of IMPLEMENTATION-PHASES.md. No Meshy credits spent during integration.
