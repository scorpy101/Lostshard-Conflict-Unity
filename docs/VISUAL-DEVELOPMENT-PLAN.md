# A manageable visual development plan

The goal is a coherent game at player height. Finish one small example of each important interaction, review it in first person and F5, then repeat its accepted approach. Keep the existing movement, networking, inventory, saves, skills, resource rules and construction systems.

## 1. Find and edit things comfortably — current checkpoint

Six named scene groups, clean Scene view and **Lostshard > World Editing Guide** provide a starting point. See [WORLD-EDITING-GUIDE.md](WORLD-EDITING-GUIDE.md). This is organization and documentation, not a new mining/building implementation.

## 2. Make one mining rock convincing — recommended next task

Phase 10 update: the Stone node 4 pilot, native-rig pickaxe action, accepted-hit chips and authoritative depletion/repeat-hit checks are implemented. Manual feel/contact acceptance, connected two-client observation and broader resource art remain pending. See IMPLEMENTATION-PHASES.md. The scope below remains the acceptance standard, not a claim that every rock is replaced.

Choose one existing stone node close to a test route. Replace its sphere visual with a deliberately shaped stylized rock prefab at the same node position and ID. Keep the visible rock and its hit area aligned. Use a small material family for stone and distinct ore accents, rather than brightly colored balls.

Pair it with the existing held pickaxe and one clear mining swing. Add restrained chips, impact feedback and a depleted appearance/visibility driven by the current server state. Decorative rocks must remain distinguishable from harvestable rocks; adding a mesh must not silently create another resource node.

Accept when: it looks good beside the skeleton in FP/F5; targeting and contact feel plausible; a complete harvest gives the existing reward exactly once; another client sees depletion; server recovery restores the node; reconnect/save behavior remains correct. Test on a separate review profile/world. Expand to the other stone/ore nodes only after this example is accepted.

## 3. Give the skeleton a coherent animation set

Audit and choose compatible clips for idle, walk/run, strafe/backpedal, jump/land, sword, pickaxe, axe, bow and fishing. Start with the mining action needed above, then movement and combat. Retarget against the existing valid Humanoid Avatars; keep the authoritative motor in charge, root motion off, aim independent, and native first-person arms copying the body poses. Keep the current backwards-facing fix and held-item attachments.

Review movement on flat ground and stairs, jumping, diagonals, tool grip/contact and FP camera intrusion on all three skeletons. Separate pose/timing problems from the known robe/backpack source skin-weight defects; clips alone cannot repair those weights.

A possible clip source is Mixamo, which Adobe currently permits for commercial games with an Adobe ID. Inspect compatibility and preview a small set before committing. No purchase or download is needed to plan this. See [Adobe's Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) and [Unity Humanoid retargeting guidance](https://docs.unity.com/en-us/engine/6000.3/manual/animation-section/animation-mecanim/avatar-creationand-setup/retargeting).

## 4. Polish one Order corner and settle the art standard

Choose a short route with one building entrance, path, tree, rock and sign. Preserve Order's accepted smooth limestone, blue slate, timber and warm daylight direction in `ORDER-ART-DIRECTION.md`. Judge shapes, bevels, texture density and silhouette next to the actual skeleton at normal playing distance. Avoid adding detail everywhere before this view works.

Make a small reusable architecture kit: floor/platform, wall, doorway, window wall and roof, using consistent dimensions and pivots. Include a temporary chest. Use editable local placeholder meshes/materials until the visual standard is accepted; retain original source assets. No new bulk Meshy requests are authorized. Matching server collision/service placement is part of any structural change.

Accept one screenshot route in FP/F5, a walkable entrance and stairs, readable sign and a consistent palette before spreading the kit throughout Order. Chaos needs its own equivalent authored benchmark, with darker stone and red accents, rather than a wholesale replacement during this pass.

## 5. Make the kit buildable through blueprints

Adapt the existing server-authoritative construction, property permissions, inventory costs, collision and save flow. Building parts use a placement blueprint/ghost with rotation, snapping and clear valid/blocked feedback; actionable tools remain physically held. Start with one platform and one wall, then doorway/window/roof. Add one placeable chest through the existing container/inventory system.

Acceptance includes rejected overlaps, ownership restrictions, costs, server-confirmed placement, reload persistence, two-client visibility and chest transfers with conserved item totals. This is planned work; it is not implemented by the hierarchy cleanup.

## 6. Expand what has already worked

Replace remaining node spheres with accepted rock/ore prefabs, expand the architecture kit, then bring Chaos and wilderness to the same standard. Add variation through a small coordinated asset family. Check repetition, navigation, collision and performance before increasing object counts.

## Keep each work session small

Use one task with a visible acceptance result: **one mining rock**, **one complete movement/action set**, or **one polished corner**. The next concrete task should be the single mining rock, including its pickaxe contact. Review that before generating or replacing dozens of assets. Update the checkpoint with what was actually tested and keep manual feel acceptance separate from scripted checks.
