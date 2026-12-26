# Skeletons and reputation

The 2026-12-25 user decisions supersede the earlier one-appearance plan.

| Murder history | Body and first-person arm variant |
| --- | --- |
| 0–4 current murders, never reached ten | Blue |
| 5–9 current murders, never reached ten | Gray |
| Ever reached ten murders | Permanently red, even after the count reaches zero |

A new character starts blue. One murder count expires per complete real-world 24 hours, including offline. Fractional days carry forward. The clock starts with the first outstanding murder; additional murders do not reset the existing clock. A count of zero clears the timer, so a later new murder starts a new 24-hour interval. Red is stored separately from the decaying count. Death, reconnect, server restart and atonement cannot clear permanent red.

Existing saves retain their counts. Since older saves lack a murder timestamp, their decay clock starts when the updated server first reads that reputation. A preexisting count of ten or more latches permanent red then. Other saves and inventory formats are retained.

Existing law rules remain: unlawful attacks can cause a short criminal flag even below five murders. That flag controls criminal name color/guards; the body thresholds above follow murder count/permanent red. Only kills that the existing server adjudicates as murder count; sparring and lawful combat retain their rules. Atonement can clear the temporary criminal flag, but no longer wipes murder history or permanent red.

The server projects the body variant to remote players; a client cannot select its public color. Nearby registered names come from the authenticated existing social protocol. Nameplates face the viewer, hide beyond 28m, and use depth testing to avoid showing through walls. Local F5 does not add a self-nameplate.

## Editing in Unity

- `Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab`: three saved variants with their supplied rigs/models. The scene instance is `Player / Playable skeleton`.
- `Animations`: three editable controllers with speed-calibrated walk/run blends, neutral grounded idles, in-place physics-driven jump poses and newly authored Punch clips on a masked right-arm layer. Supplied clips are preserved. The CharacterController drives movement; Animator root motion is disabled.
- `Materials`: supplied base-color and normal maps, generated metallic/smoothness maps, flame/smoke materials and particle masks. Roughness is converted into smoothness alpha. Original FBX/PNG files remain under `Assets/Skeleton_Variants`.
- `Burning crown and smoke`: edit particle lifetime/size/rate/noise, emitter offset and `SkeletonHeadFlame.brightness`. Fire follows the head; smoke simulates in world space for a short trail. Point lights flicker without shadows. Native Particle Systems are used; no VFX package or paid generation was added.
- `Meshes/* animated forearms.asset` and `Main Camera / First person presentation / Animated Meshy arms`: native skinned forearms/fingers, excluding shoulder/cape fragments. The view copies the actual body bone/model poses; stable `viewOffset=(0,0.45,0.35)` replaces jump zoom/strike rotation. A right-forearm view-only continuation hides its proximal seam during punches. F5 hides the view rig and shows the world body.
- `Held Items`: editable temporary weapon/tool prefabs, materials, catalog and finger-grip mask/clip. `SkeletonHeldItems` binds them to native hands in world/first-person views, including existing packed/expanded remote equipment. Replace saved prefabs/catalog entries when final art is ready.
- `Player Nameplate.prefab`: editable name size, distance and style. Body and name colors can differ briefly for a low-murder player carrying the preexisting temporary criminal flag.
- `SkeletonCharacterVisual` exposes Facing Turn Seconds (0.12), Punch Seconds (0.42) and Falling Grace Seconds (0.16). S faces forward and uses reversed clips; S+D faces −45° (reverse W+A), S+A +45°. Camera/server aim remain independent. Idle hips are aligned over the feet as well as keeping the torso upright.
- `LocomotionReviewSetup` is the current scoped animation/view helper; `HeldItemSetup` creates temporary held assets. Both reapply setup defaults. Prefer saved prefab/material/controller edits for routine art work. Do not rerun older whole-avatar/UI/Order installers over the integration.

No attack, death, crouch or swim clips were included in the delivered bundle. The authored unarmed punch and temporary weapon/tool models are now visible locally in first person and F5. Weapon-specific attack/bow/fishing poses, additional consumable models, remote attack events, dedicated death/crouch/swim clips, broader NPC conversion and wider performance/network acceptance remain later work. Source robe/backpack weight deformation remains separate; see MESHY-DEFORMATION-GUIDE.md.
