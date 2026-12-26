Mob follow-up: phase 13 now integrates the acquired wolf/rabbit/goblin/zombie rigs and a temporary authored chicken through existing wildlife. See MOBS-AND-START-MENU.md. The skeleton acquisition history below remains separate from creature integration.

# Skeleton animation acquisition and integration checklist

Implementation checkpoint: 2026-12-25. User approved the pilot and follow-up mining interaction. Presets exported from the existing Meshy web session at no credit charge; no paid animation, rigging or Text to Motion requests submitted. See phase 10 of IMPLEMENTATION-PHASES.md for results and limitations.

## What we already have

Read-only Unity inspection found four Humanoid clips in each supplied Blue/Grey/Red animated FBX: Walking, Running, Run_02 and Regular_Jump. The character-only FBXs have no clips. Existing saved controllers also contain generated idles, reverse gait and the temporary punch. Keep those as rollback/fallback until replacements pass review.

The project already supports crouched controller height/speed and a crouch movement flag. Importing crouch animation still needs controller blending, camera/hand review and remote presentation checks; it does not require replacing the movement system.

## Acquisition route and cost

Meshy's [web animation guide](https://docs.meshy.ai/en/webapp/guides/animate) says preset additions cost no credits, although most require a paid plan. Export FBX with All Added animations and the same Unity Humanoid skeleton template as the supplied character. Use one existing skeleton as the animation donor, then verify retargeting on all three variants before exporting redundant copies. Preserve original FBX files.

The [API pricing](https://docs.meshy.ai/en/api/pricing) is different: 3 credits per action. A four-action pilot would be 12 credits, excluding any new rigging. The [v2 Animation API](https://docs.meshy.ai/en/api/v2/animation) requires an owned successful rig task; a local rigged FBX alone is not that task ID. Do not initiate paid rigging, animation or Text to Motion without explicit approval. The previous 500-credit key restriction is not an animation spending authorization.

## Specific candidates to preview

Names/IDs checked against Meshy's [official library](https://docs.meshy.ai/en/api/animation-library). These are candidates, not visually accepted clips.

| Need | Preset candidates / action IDs |
| --- | --- |
| Neutral rest | `Idle` / 0 |
| Relaxed gait comparison | `Casual_Walk_inplace` / 613 |
| Backpedal comparison | `Walk_Backward_inplace` / 679 |
| Unarmed strike | `Right_Jab_from_Guard` / 192; `Left_Jab_from_Guard` / 191 |
| Sword | `Right_Hand_Sword_Slash` / 219; `Thrust_Slash` / 240 |
| Axe candidate | `Charged_Axe_Chop` / 237 |
| Crouch directions | `Cautious_Crouch_Walk_Forward_inplace` / 616; `Cautious_Crouch_Walk_Backward_inplace` / 615; `Cautious_Crouch_Walk_Left_inplace` / 617; `Cautious_Crouch_Walk_Right_inplace` / 618 |
| Bow later | `Archery_Shot` / 224 |

Keep current jump/run initially; choose replacements only after comparing their actual motion. The library has no presets named mining, pickaxe, woodcutting or lumber in the checked listing. Dedicated mining and a convincing work chop remain gaps to inspect/author, not confirmed library features.

## Axe: a working tool that also fights

The primary use case is repeated tree chopping, not a theatrical combat move. Preview the axe candidate against a tree trunk with the existing held axe. Inspect strike height, blade direction, grip, recovery and repeatability. Its name/category does not establish suitability for woodcutting.

Start with one practical chop shared by tree gathering and melee if it reads correctly in both. Let target context choose wood chips/chop feedback versus combat feedback; preserve existing authoritative reach, hit validation, rewards, health and cooldowns. Animation timing must not grant extra hits or harvests. If contact angle/recovery differs too much, retain separate work/combat variants from a common base. Do not force an overhead axe motion onto a pickaxe: mining needs its own grip and lower contact point.

## Proposed implementation order

- [x] Inspect supplied clip inventory and check official library, export route and costs.
- [x] User approved the revised scope.
- [x] Exported pilot and four in-place crouch directions from the existing blue rig. Bundle contains 12 Humanoid clips, including the four previous movement clips. Neutral idle remains available for comparison; the calibrated upright idle stays active.
- [x] Imported donor separately, with a valid existing Avatar and saved editable action clips/controllers. Source ZIP is preserved in Incoming.
- [x] Reviewed FP/F5 captures, retained native arm pose copying and root-motion-off movement. Right-arm-only masking avoids full-body charge/camera intrusion; view-only continuation preserves forearm boundaries during strikes.
- [x] Scripted all 12 action/variant combinations on shared remote-prefab rigs. Actual connected two-client attack-event replication remains a separate follow-up; no new wire flags were added.
- [x] Added crouch loops/transitions, removed crouch mesh squash and checked actual crouch/back-right/stand/jump input plus native bone synchronization.
- [x] Built Stone node 4's editable outcrop, pickaxe work action and accepted-hit chips; live reward/depletion/repeat-hit checks passed. Axe tree work and air-melee select the same stroke; tree cut state and wood chips verified.
- [ ] Manual feel/contact acceptance before broadening rock/ore art. The charged Meshy axe preset was unsuitable for repeated work, so the active axe and mining clips are temporary authored native-rig work arcs, not dedicated Meshy library mining clips.
- [ ] Bow/fishing/death/hit reactions, wider gait comparison, connected remote attack-event replication and standalone-build acceptance remain later work.

Acceptance: visually inspect hand/tool contact and FP camera intrusion; script-check retained movement, equipment switching and server action limits on the isolated review world; test two-client presentation where affected. Save a checkpoint and captures. Manual feel acceptance remains separate from scripted checks. No claim of completed import until source clips are obtained and tested.

Place new exported ZIP/FBX files in `ArtSource/Animations/Meshy/Incoming` for the import pass; keep donor sources outside the live character folders until inspected.
