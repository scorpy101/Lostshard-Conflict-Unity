"""Blender background preparation for a static architectural or prop asset."""
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

source, master_folder, staging_folder, size, town, asset, *options = sys.argv[sys.argv.index('--') + 1:]
runtime_target = int(options[0]) if options else 50000
master_folder = Path(master_folder)
staging_folder = Path(staging_folder)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=source)
objects = list(bpy.context.scene.objects)
meshes = [obj for obj in objects if obj.type == 'MESH']
if not meshes:
    raise RuntimeError('GLB contains no meshes')

points = [obj.matrix_world @ Vector(corner) for obj in meshes for corner in obj.bound_box]
low = Vector([min(p[i] for p in points) for i in range(3)])
high = Vector([max(p[i] for p in points) for i in range(3)])
extent = max(high - low)
if extent <= 0:
    raise RuntimeError('Invalid mesh bounds')
scale = float(size) / extent
anchor = Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, low.z))
placement = Matrix.Scale(scale, 4) @ Matrix.Translation(-anchor)
for obj in objects:
    if obj.parent is None:
        obj.matrix_world = placement @ obj.matrix_world
bpy.context.view_layer.update()


def upstream_image(socket, visited=None):
    visited = set() if visited is None else visited
    for link in socket.links:
        node = link.from_node
        if node.name in visited:
            continue
        visited.add(node.name)
        if node.type == 'TEX_IMAGE' and node.image:
            return node.image
        for entry in node.inputs:
            if entry.is_linked:
                image = upstream_image(entry, visited)
                if image:
                    return image
    return None


materials = []
for index, image in enumerate(bpy.data.images):
    if image.type != 'IMAGE' or not image.has_data:
        continue
    old_format = image.file_format
    try:
        image.file_format = 'PNG'
        image.save(filepath=str(master_folder / f'Source_{index}.png'), save_copy=True)
    finally:
        image.file_format = old_format
used = {slot.material for obj in meshes for slot in obj.material_slots if slot.material}
for index, material in enumerate(sorted(used, key=lambda m: m.name)):
    entry = {'name': material.name, 'baseColor': '', 'normal': ''}
    shader = next((n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if material.use_nodes else None
    if shader:
        for socket_name, prefix, key in [('Base Color', 'BaseColor', 'baseColor'), ('Normal', 'Normal', 'normal')]:
            image = upstream_image(shader.inputs[socket_name])
            if image:
                filename = f'{prefix}_{index}.png'
                old_format = image.file_format
                try:
                    image.file_format = 'PNG'
                    image.save(filepath=str(staging_folder / filename), save_copy=True)
                    entry[key] = filename
                finally:
                    image.file_format = old_format
    materials.append(entry)

# Preserve the editable, textured master before simplifying the runtime copy.
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(master_folder / 'Master.blend'))
triangles = sum(len(obj.data.polygons) for obj in meshes)
ratio = min(1.0, runtime_target / max(1, triangles))
if ratio < 1:
    for obj in meshes:
        modifier = obj.modifiers.new('Runtime simplification', 'DECIMATE')
        modifier.ratio = ratio

bpy.ops.object.select_all(action='DESELECT')
for obj in objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.export_scene.fbx(filepath=str(staging_folder / 'Model.fbx'), use_selection=True,
                         object_types={'MESH', 'EMPTY'}, axis_forward='-Z', axis_up='Y',
                         bake_anim=False, use_mesh_modifiers=True, apply_unit_scale=True)
info = {'town': town, 'name': asset, 'materials': materials, 'targetMeters': float(size)}
# The marker is written last so interrupted jobs can be resumed.
(staging_folder / 'assetinfo.json').write_text(json.dumps(info, indent=2), encoding='utf-8')
