import bpy, math, json, os
from mathutils import Vector
root = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r'C:\Users\User\Desktop\Order.fbx')
objects = [o for o in bpy.context.scene.objects if o.type == 'MESH']
report = []
for o in objects:
    points = [o.matrix_world @ v.co for v in o.data.vertices]
    report.append({'name':o.name,'dimensions':list(o.dimensions),'vertices':len(points),
                   'min':[min(v[i] for v in points) for i in range(3)],'max':[max(v[i] for v in points) for i in range(3)]})
with open(os.path.join(root,'source-inspection.json'),'w') as f: json.dump(report,f,indent=2)
points = [o.matrix_world @ v.co for o in objects for v in o.data.vertices]
lo = Vector([min(v[i] for v in points) for i in range(3)])
hi = Vector([max(v[i] for v in points) for i in range(3)])
center = (lo + hi) / 2
extent = max((hi-lo).x, (hi-lo).y)
mat=bpy.data.materials.new('Clay');mat.diffuse_color=(.65,.72,.77,1)
for o in objects:
    o.data.materials.clear();o.data.materials.append(mat)
bpy.ops.object.camera_add(location=center+Vector((0,0,extent*1.5)))
camera=bpy.context.object;camera.rotation_euler=(0,0,0);camera.data.type='ORTHO';camera.data.ortho_scale=extent*1.15
camera.rotation_euler=(Vector(center)-camera.location).to_track_quat('-Z','Y').to_euler()
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL'
scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True
scene.display.shading.cavity_type='BOTH';scene.display.shading.background_type='WORLD'
scene.world=bpy.data.worlds.new('Review World');scene.world.color=(.05,.05,.05)
scene.render.resolution_x=1200;scene.render.resolution_y=1200;scene.render.resolution_percentage=100
scene.render.filepath=os.path.join(root,'source-top.png');bpy.ops.render.render(write_still=True)
camera.location=center+Vector((extent*.8,-extent*.9,extent*.8))
camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=extent*1.5
scene.render.filepath=os.path.join(root,'source-perspective.png');bpy.ops.render.render(write_still=True)
