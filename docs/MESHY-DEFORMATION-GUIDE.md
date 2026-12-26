# Improving the skeleton's backpack and robe

The movement timing has been corrected in Unity. Stretching clothing or a bending backpack is a separate issue involving the mesh, its bone weights, or the bind pose. Bone weights tell each vertex which bones to follow. For example, backpack vertices influenced by an upper arm can stretch when that arm swings. This is a likely cause, not a confirmed per-vertex diagnosis of your model.

Start by playing the same walk, run and jump on the original character in Meshy. If the same distortion appears there, fix the source rig before exporting again. If it only appears in Unity, compare the FBX's Humanoid mapping, reference pose and scale first; do not spend credits regenerating the character immediately.

## Try this in Meshy

Keep your current export as a backup and work on a duplicate model.

1. Open **Animate**, select the character, and choose **Rig** in the viewer toolbar.
2. Choose **Humanoid**, then **Next**. Center the model, face it forward, and set a consistent height.
3. Advance to joint placement. Position the shoulder, elbow, wrist, groin, knee and ankle markers on the underlying skeleton's joints. Do not put a shoulder marker on the backpack or a hip marker on the edge of the robe. Check the chin marker as well.
4. Confirm the rig and preview the walk, run and jump before exporting. A clear A/T pose with space between arms and torso helps automatic rigging.
5. If overlapping geometry or uneven topology causes pinching, try **Remesh** on a copy and rig that copy again. Compare the silhouette and texture quality; remeshing can change both and is not a guaranteed weight fix.

These controls and the re-rig/remesh troubleshooting path are documented in [Meshy's rigging guide](https://docs.meshy.ai/en/webapp/guides/3d-model/rigging).

## If automatic re-rigging still deforms the clothing

Use Blender for precise weight correction rather than repeatedly generating new models. Meshy describes weights, topology and bind-pose mismatch as separate causes in [its deformation guide](https://www.meshy.ai/topics/ai-3d-in-practice/ai-models-break-when-animated).

- **Backpack:** the main bag should mostly follow the chest/upper spine. Remove accidental arm or thigh influence from the bag body. For a rigid bag, separating the bag and parenting it to an appropriate chest bone can be simpler; straps may need different weighting.
- **Robe:** shoulders and upper torso should follow nearby body bones; the lower robe needs a controlled blend of pelvis/thigh influences. Binding the entire robe rigidly to the chest usually creates leg clipping. Test the most bent knee and widest stride poses while correcting weights.
- **Topology:** add or redistribute geometry only where a fold needs to bend. More polygons alone do not fix wrong weights. Cloth simulation is a separate feature, not an automatic repair.

Correct one variant first. If all three use identical vertex order, topology and armature, weights can potentially be transferred; do not assume this for independently generated Meshy variants.

Export the corrected rigged FBX and animations into a new folder, keeping the existing originals. Preserve the rig hierarchy where possible. Compare in Unity before replacing the saved playable prefab; the current controllers, materials, reputation logic, effects and camera setup can be reused.

No paid Meshy regeneration was performed during this Unity polish pass.
