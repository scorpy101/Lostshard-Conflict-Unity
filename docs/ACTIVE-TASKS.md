## GitHub sharing checkpoint - 2026-12-27

- [x] Separate public repository: https://github.com/scorpy101/Lostshard-Conflict-Unity, branch main.
- [x] Full source/project and 1,337 Git LFS art objects uploaded (8.9 GB); local review saves, logs, caches and build outputs excluded.
- [x] Public unauthenticated source access and remote commit checked. README includes current Unity scene, matching server setup and LFS clone instructions; automatic source ZIP art may be pointers.
- [x] Existing phase-19 Windows player and matching server published as an optional release ZIP; ZIP CRC verified, no personal worlds included.
- [x] Repository-local author identity corrected to scorpy101 using GitHub's noreply address. Global Git settings and inherited historical authors remain unchanged.

This is a publishing checkpoint, not a new gameplay test or manual acceptance pass.

## Current character checkpoint: camera-relative arms and chicken death (phase 19)

- [x] Saved canonical first-person rigs for Blue/Grey/Red; movement direction no longer rotates/mirrors the view pose. Existing native action clips/grips retained.
- [x] Chicken side-fall, grounded held corpse pose, disabled aim collider, loot removal and same-ID respawn checked live.
- [x] 504 controlled direction/stance/action comparisons and changing native gait samples passed; existing live damage feedback regression passed.
- [x] Updated playable-scene Windows build and headless startup check; source/scene saved in Edit mode.
- [ ] Manual visual/transition/diagonal real-input feel, graphical multiplayer and full player defeat/respawn acceptance remain open.

See phase 19. Current launcher remains `_codex_build/wildlife-feedback17/player`. Chicken lifecycle verification advances the checklist; broader untested goals are not marked complete.

## Shareable gameplay preview - 2026-12-26

- [x] Export and verify a 34-second, 1280x720, 24fps H.264 MP4 showing Order, building, wildlife, skeleton variants/actions, combat, crafting and skills. Output: `_codex_build/friend-preview/Lostshard - Quick Preview.mp4` (16.2 MB, silent captions).
- [x] Inspect contact sheet and decode all 816 frames. Separate copied world/profile used; owned server stopped, connection preferences restored, original worlds untouched. UI inserts reuse existing project review screenshots.

## Current work: creature population and hit feedback (phase 18)

- [x] Increase all five populations, including additional daytime goblins, meadow rabbits/chickens and mixed outer approaches; preserve original IDs/homes and safe-town rules.
- [x] Saved rounded mob aim capsules, authoritative hit volumes and knockback; red nonlethal/lethal flashes with color restoration.
- [x] Authoritative player push with safe shorter landings, smooth controller movement, saved mild screen tint and camera kick; FOV unchanged.
- [x] Population/combat/header server tests, common murder-law regression and scripted Unity capsule/red-flash/real goblin/player-hit checks passed on isolated data.
- [x] Correct playable-scene Windows package, matching server and headless/solo-host startup checks. Launcher/Editor point to the combined output.
- [ ] User manual population/feel and two graphical-client acceptance remain open.

See phase 18 and MOBS-AND-START-MENU.md. Output remains named `_codex_build/wildlife-feedback17`. Reopen the world/server for the additional populations. Mining/leveling, building, inventory, skeleton idles/jab/jump and original saves are preserved. Unity is saved/stopped in Edit mode.

## Current work: supplied mineable rocks and terrain leveling (phase 17)

- [x] Replace scenery-only/placeholder rocks and old outcrop visuals with supplied Stone1/2/3 prefab variants and resource tints.
- [x] Shared identities/hit boxes and synchronized depletion for all 330 visible deposits; preserve original art.
- [x] Building Plan G leveling: saved 4.5m pad, blended edges, pickaxe requirement, protected-area/occupancy/building checks and rollback.
- [x] All-330 server mining, grading/reload/protection/rollback and cleared-pad respawn checks; 66-piece building matrix and legacy plan/damage checks.
- [x] Actual Unity pick clicks, G input, steep-site foundation placement and terrain collider checks; second network connection and matching Windows package smoke.
- [ ] Manual appearance/feel, graphical multiplayer and long-session acceptance remain open.

See MINING-AND-TERRAIN.md. The launcher and Editor solo-host fallback now use `_codex_build/rocks17`.

## Current work: building damage, admin materials and FOV (phase 16)

- [x] Server-authoritative axe/pick damage, persisted health, paid-material loot and support-chain removal with atomic rollback.
- [x] Authorized `/buildmode on|off`, saved Services buttons and physical test kit; free pieces produce no salvage.
- [x] Saved editable FOV panel, title/backpack entry points, 55-100 slider and reload persistence.
- [x] Damage/refund/permission/rollback server tests, modular 66-combination matrix, legacy building and inventory smoke checks.
- [x] Scripted Unity tool-click/loot/admin/slider/reload checks; updated Windows player and packaged-server startup smoke.
- [ ] Manual visual/feel and graphical multiplayer acceptance remain open.

See BUILDING-DAMAGE-AND-VIEW.md. Current executable includes the saved phase-15 side jab; older executable statements below are historical.

## Current character feedback: side-to-center jab (phase 15)

- [x] Replace the rejected fully centered, independently turning fist with a compact jab from the right side to the crosshair.
- [x] Saved native closed-fist/forearm poses on Blue/Grey/Red; stable wrist and eased transitions from the normal hand pose.
- [x] 2,646 Unity samples, contact/cutoff/skin checks and 27 retained jump-centering checks pass; current Console clean.
- [ ] User manual visual/feel acceptance. No new standalone build; current modular phase-14 executable still has the previous punch.

See phase 15. Scene is saved and stopped in Edit mode; prior idle/jump setup and unrelated construction preserved.

## Current work: modular construction (phase 14)

- [x] Inspect and reuse existing construction, inventory, equipment, plot, networking and persistence systems.
- [x] Inspect supplied V2 references; create/review four Unity art benchmarks and an original reusable texture/material library.
- [x] Generate 66 saved piece/tier prefabs, simple colliders, snap markers and rendered icons.
- [x] Physical Building Plan item/recipe/icon, saved radial UI, tier selection, reusable blue/red previews and compatible snapping.
- [x] Server placement, costs, permissions, ownership, upgrades/health, doors, persistence and rollback; retain legacy construction.
- [x] Server 66-combination matrix and initial scripted Play Mode item/picker/placement/door/collider checks.
- [x] Complete house/roof/open-landing pass, second protocol connection, concurrent placement/debit, server restart and input checks.
- [x] All 60 static collider variants match shared hulls; six moving-door variants retain independent leaves.
- [x] Final Windows build, packaged server, headless startup and documented checkpoint handoff.
- [ ] Two graphical-client views, long-session/large-building and real-latency acceptance.
- [ ] Manual feel and art acceptance.

See MODULAR-BUILDING.md. Current evidence is in `_codex_build/modular-building14`; original saves remain untouched.

## Current character checkpoint: standing idle and first-person aiming (phase 14)

- [x] Supplied Idle_9 standing idle on Blue/Grey/Red; saved looping clips and calibrated ground height.
- [x] First-person bare-fist jab points/travels along camera center while moving/looking; saved Inspector controls.
- [x] Center jump hands horizontally while retaining source jump pose, height and depth.
- [x] Unity keyboard transitions, 594 jab samples, 27 jump samples and native skin checks passed; current Console clean.
- [ ] User visual/feel acceptance, two-client playback and updated Windows build; executable remains phase 13.

See phase 14 in IMPLEMENTATION-PHASES.md. Unity is saved/stopped in Edit mode. Original source FBX bytes preserved; older idle setup tools must not overwrite new controller assignments.

## Current checkpoint: animated mobs and start menu (phase 13)

- [x] Connect Meshy goblin/zombie/rabbit/wolf saved rigs/controllers/materials to existing wildlife snapshots.
- [x] Author a temporary skinned rooster and native-bone animal attack/hurt fillers; preserve supplied originals.
- [x] Observe server-driven chase/attack/hit/death/loot removal and zombie melee in Unity.
- [x] Saved cover screen, Singleplayer/create/reopen, Multiplayer Join, remembered name and F10 title return.
- [x] Recover the existing profile's canonical server name without resetting identity or bypassing rename policy.
- [x] Scripted rig, live combat and menu lifecycle tests passed on separate review profiles/saves.
- [ ] Manual deformation/gait/contact acceptance, two-client creature presentation, complete defeat/respawn loop.
- [ ] Steam identity/lobbies, richer bird/animal clips and further construction checklist work.

Both building-plan and inventory regressions passed after sequential reruns (initial concurrent-build file locks are documented). Windows build and packaged-server startup passed; see phase 13 for the final build status. See MOBS-AND-START-MENU.md and phase 13. Phase 12's acquisition-only statements below are historical; the sources are now integrated.

## Latest acquisition checkpoint: mob animation sources (phase 12)

- [x] Locate and inspect all five original static/unrigged mob FBXs; preserve them.
- [x] Retrieve separate 10K rigged wolf/rabbit/goblin/zombie exports from Meshy web at zero credits; verify all 23 clips in Blender.
- [x] Preserve ZIPs, extracted FBX/textures, clip manifest/checksums and inspection under `ArtSource/Animations/Meshy/Incoming/Mobs-2026-12-26`.
- [ ] Chicken bird rig/animation set; wolf bite and animal hurt clips.
- [ ] Unity import, Avatar/Generic checks, materials/scale, saved controllers, existing AI integration and in-game acceptance. These sources are not integrated yet.

Current playable implementation remains phase 11 below. No gameplay or scene edits during acquisition.

## Current checkpoint: world feedback and building plan (phase 11)

- [x] Running-reference punch framing across standing/walking/running; held-tool 90-degree correction.
- [x] Accepted rock family across stone and ore nodes; leafy berry bushes; preserve resource IDs and rewards.
- [x] Named Order/Chaos enter/leave notices and authorable private-claim labels.
- [x] B building plan menu, R rotation, snapped foundations/floors/walls/doorways/crossed windows/roofs/stairs, crafted door and E toggle.
- [x] Authoritative atomic material costs, protection, overlap, support, rollback and save/reload; shaped collision/landing for stairs and roofs.
- [x] Wildlife wandering/chasing, recoil/stagger/flash; remove Creature hit message.
- [x] Live scripted construction, stair walking, wildlife, boundary, punch and inventory regression checks. See phase 11 for evidence and limits.
- [ ] Manual feel/contact/placement review; full defeat/respawn acceptance; real two-client action replication.
- [ ] Next construction work: richer piece art, roof corners, whole-piece demolition, tiers/stability and chest placement over existing container systems.
- [ ] Private plot rename persistence and longer navigation tests around complex obstacles.

Fresh Windows build succeeded with zero errors and two grass-shader deprecation warnings; headless startup passed, not full standalone gameplay acceptance. Unity is saved in Edit mode. Launcher now targets phase 11. See BUILDING-PLAN-GUIDE.md for controls, costs and saved editable assets. No Meshy credits spent. New review world is isolated from original saves.

## Previous checkpoint: animation and mining pilot


- [x] Export/import Meshy punch, sword, idle/axe candidates and four crouch directions without paid requests.
- [x] Install tool-specific action selection, shared axe tree/melee stroke and separate native-rig mining work arc; keep existing movement/authority.
- [x] Replace Stone node 4's sphere with a saved 90-triangle outcrop and matching convex hit area; preserve resource ID/location/depletion.
- [x] Emit wood/stone chips only for accepted gathering results and ignore the player's own capsule in relevant aim checks.
- [x] Scripted action checks on all three variant rigs, actual crouch/back-right/stand/jump/native-arm synchronization, tree cuts/chips, mining reward/depletion/rejected repeat and recovery presentation. Console clean.
- [ ] User manual feel/contact acceptance; broader rock/ore replacement follows that review.
- [ ] Connected two-client attack-event replication, remaining bow/fishing/hit/death clips and an updated standalone build.

Latest checkpoint is phase 10. Scene is saved; Unity left in Edit mode with the guide and pilot rock selected. See ANIMATION-ACQUISITION-PLAN.md for completed versus pending steps.

## Previous checkpoint: world organization and visual plan

The animation plan below was approved and advanced by the phase 10 pilot above; its older pending statements are superseded.

- [x] Group the saved playtest hierarchy without moving existing objects or changing gameplay references.
- [x] Remove Scene-view UI/camera clutter through editor visibility; retain live Game-view UI.
- [x] Add World Editing Guide shortcuts and explain anchors, saved/generated content and safe visual edits.
- [x] Record a staged visual plan and verify the reorganized scene in Unity on the separate review profile.
- [x] One mineable rock visual/pickaxe pilot implemented using an existing resource ID; manual feel acceptance remains pending above.
- [ ] Proposed later: coherent animation set, one polished Order corner and architecture kit, modular blueprint construction/chests, then expand accepted assets. These are not implemented by this cleanup.

Latest checkpoint: phase 9 in IMPLEMENTATION-PHASES.md. Unity is stopped in Edit mode, saved and framed on Order; World Editing Guide is open. See WORLD-EDITING-GUIDE.md and VISUAL-DEVELOPMENT-PLAN.md. This supersedes older editor-state handoffs below.

## Latest feedback: backward movement, native arms and held tools

- [x] Remove rejected Meshy preview placements from the playable scene; preserve downloaded art/references. No further generations authorized.
- [x] Reverse walk/run for backward movement; S+D faces forward-left and S+A forward-right, retaining camera/server aim.
- [x] Stable native forearm rendering without jump/punch rig zoom; shared body/view poses, revised brace/punch and stair-contact grace.
- [x] Align idle hips over planted feet on all three variants.
- [x] Editable temporary swords, axes, picks, bow, fishing rod and berries, with native hand sockets, finger grip, F5/first-person switching and existing remote equipment compatibility.
- [x] Scripted live movement/arm/ten-item checks and rendered inspection; native Console clean. Evidence and limits are in phase 8.
- [ ] Next building pass: blueprint selection and snapped platforms/walls/doors/windows/roofs, with placeable chests, adapting existing construction/container systems. Not implemented in this pass.
- [ ] Subjective manual feel acceptance and an updated standalone build; current follow-up is verified in Unity Play Mode, while the Windows build remains phase 7.

## Previous feedback: animated arms, punch, stance and facing

- [x] Replace static hand/bob with skinned arms copying real character bone animation.
- [x] Keep jump hands visible at the sides and connect the punch arm through the screen edge.
- [x] Add an authored unarmed punch with finger closure, visible in first person and F5.
- [x] Correct all three idle root/torso poses and foot contact.
- [x] Smoothly face actual diagonal, sideways and backward movement while retaining camera/aim controls.
- [x] Test bone synchronization, preview variants, real attack input, facing, idle and retained movement/F5 behavior; inspect rendered captures and Console.
- [x] Updated Windows build (zero errors), startup smoke and final live handoff; native Console clean.
## Latest feedback: movement, reputation previews and safety rails

- [x] Smaller native first-person hand; movement-driven grounded bob and stop settling.
- [x] Calibrate the three gait controllers to actual speed; retain motor speeds.
- [x] Synchronize takeoff/apex/descent/landing to physics and remove duplicate positive root-height arc.
- [x] Owner-only temporary murder-count controls in saved Services UI, server allowlist and non-owner refusal.
- [x] Blue/gold/red variant flames and lights; retain smoke trails.
- [x] Solid inner/outer spiral, bridge and terrace guards; open landings; synchronize server collision.
- [x] Live input/UI/CharacterController checks and server regression tests; reviewed screenshots.
- [x] Meshy re-rig/weight correction instructions: MESHY-DEFORMATION-GUIDE.md.
- [x] Updated Windows build (zero errors), startup smoke and final review state.

Source robe/backpack deformation still needs corrected weights/topology from Meshy or Blender. Timing fixes do not repair mesh weights. This remains a playable development checkpoint, not a finished release.
# Active implementation tasks

## Supplied skeleton integration · 2026-12-25

- [x] Preserve the live unsaved scene and source/import settings before integration.
- [x] Import all three supplied animated FBXs as valid Humanoid avatars; bind source color/normal maps and packed metallic/smoothness materials.
- [x] Save editable variants, locomotion controllers, generated idle, native first-person arms and real head fire/smoke/lights; connect local and remote players/F5.
- [x] Remove species-selection UI and login species handling.
- [x] Implement 0–4 blue / 5–9 gray / 10-ever permanent red, persisted offline daily decay and reset protection; verify migration/reload.
- [x] Replace normal click pickup with atomic drag-release moves, merges, swaps and right-drag half stacks; test canceled drops, legacy cursor recovery and conservation.
- [x] Add authoritative nearby player names with law colors, depth occlusion and a visible murder count.
- [x] Scripted live checks for real F5 input, walk/run/jump/crouch, all three variant poses, effects, multi-client reputation/nameplates and direct inventory gestures.
- [x] Final Windows build succeeded with zero errors; startup smoke passed; left a healthy blue skeleton outdoors in F5 view.


## Meshy asset pipeline · 2026-12-25

- [x] Order/Chaos collection follow-up: 27 Order + 23 Chaos images validated as 50 distinct single-image assets; faction prefixes preserve duplicate source names. Assigned per-asset 1,200–15,000 triangle targets, 2K/4K stylized PBR maps. Full first-pass estimate: 750 credits.
- [x] User selected seven pilot assets (Bank, Garden Tree, Welcome Hall; Skull Entrance, Atonement Shrine, Forge, Tunnel Straight). Default selection and estimated credit cap are restricted to these seven / 105 credits; the remaining 43 wait for review. 25 offline tests passed, including collection separation and selection/budget guards.
- [x] Seven approved pilot assets generated/downloaded using the saved Codex Meshy MCP environment key in memory: 15 credits each / 105 total reported by Meshy. User reported a 500-credit key limit. All seven imported with bound maps; user rejected the art after review. Scene placements removed; the other 43 were never submitted.

- [x] Standalone image-drop Python tool, JSON categories/asset targets/style settings, official Meshy v2 request construction and automatic FBX/map downloads.
- [x] Offline cost plan, explicit typed spending confirmation, estimated batch budget, bounded concurrency/rate pacing, persisted IDs/progress, resume and completed-output skipping.
- [x] Generated-only editable URP materials and FBX remaps; synthetic local FBX verified in the running Unity Editor. No gameplay, networking, scene, package or project-setting changes.
- [x] 18 offline tests passed, including mocked approved generation/download/rerun, refusal, budget, unknown POST safety and free resume. README and empty input/output folders added.
- [x] Actual single-image v2 generation/download/import/skip verified; 26 offline tests passed after fixing editable-material receipts and full-resolution texture metadata. Multi-material naming still needs an actual sample. Keep the downloaded art until the user's decision; no further spending authorized.

Run instructions: `tools/meshy/README.md`. Input: `ArtSource/MeshyInput/`; output: `Unity/Assets/Art/Generated/`. The already integrated supplied skeleton models remain separate from this tooling.

## Current pass: user feedback

- [x] Depth-tested, outward-facing entrance lettering and solid sign backings.

- [x] Solid rocks / garden trunks; keep added Order decoration collision synchronized with the server.

- [x] Reliable single-destination dragging into the hotbar, including swaps and queued reads.

- [x] Dense editable meadow patches with clear paths; three full-size terrace trees and a central waterfall.

- [x] Replace blocky chop marks with a bottom-screen 0–6 hit counter; show an animated, replaceable first-person skeleton hand.

- [x] Slightly longer server-authoritative melee reach.

- [x] Server-backed public chat visible in the HUD, with fade and input recall.

- [x] Targeted live checks, captures and updated build/checkpoint.

## Previous checkpoint

User authorized continuous phased work during the current usage window. Preserve existing systems, keep changes reviewable and update this sheet as verified results land. Character FBX is pending from the user.

- [x] Inventory workspace foundation: saved backpack, side tabs, right extension, existing actions and live checks.

- [x] Import the user's Order FBX without modifying the original.

- [x] Inspect Order geometry and establish a smooth authored architecture kit matching its footprint and supplied landmark references.

- [x] Build Order perimeter/gates, bank, spawn house and central circulation with editable materials/prefabs.

- [x] Integrate authored Order into the playable scene, keeping collision, services and spawn consistent with the server.

- [x] Expose terrain material controls and replace the old town texture treatment around Order.

- [x] Complete Shift-click transfers, hotbar swaps and left/right drag distribution through authoritative inventory transactions; verify conservation and persistence.

- [x] Improve action guidance and expose ten existing skills with progress, training hints and combat skill lowering.

- [x] Add 39 rendered item icons, resource-node visuals, server depletion feedback and contextual service interactions.

- [x] Test spawn stairs, bank approach, deposits/withdrawals, magic-shop access, workbench interaction, mining and the hunt/loot/turn-in/bank flow in the separate review world.

- [x] Record live captures and update the changelog.

- [x] Complete Windows player build and final visual follow-up (rounded panel import / skill fills / scroll reset). Final build succeeded; standalone startup smoke check found no exceptions/errors.

- [x] Supplied skeleton FBXs integrated in the current character phase; obsolete species UI removed.

The feedback pass is checkpointed. Continue from the latest IMPLEMENTATION-PHASES.md section when new assets arrive; keep untested broader scope separate.

Known remaining scope: weapon-specific viewmodels and bespoke attack/death/crouch/swim animations; wider NPC art; containers and full modular building; plot upkeep/town upgrades; broader multiplayer, existing-save migration, performance and visual polish. The current result is a playable development checkpoint, not a finished release.
