import bpy, math
from mathutils import Vector
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=r'C:/Users/User/Desktop/Lostshard-Conflict-Unity/ArtSource/Generated/OrderLandmarks/LightSpiral/Master.glb')
pts=[o.matrix_world @ v.co for o in bpy.context.scene.objects if o.type=='MESH' for v in o.data.vertices]
lo=[min(p[i] for p in pts) for i in range(3)]
hi=[max(p[i] for p in pts) for i in range(3)]
print('BOUNDS',lo,hi,len(pts))
for j in range(10):
    q=[p for p in pts if lo[2]+(hi[2]-lo[2])*j/10 <= p.z <= lo[2]+(hi[2]-lo[2])*(j+1)/10]
    if q: print('SLICE',j, round(sum(p.x for p in q)/len(q),2), round(sum(p.y for p in q)/len(q),2), 'range',round(min(p.x for p in q),2),round(max(p.x for p in q),2),round(min(p.y for p in q),2),round(max(p.y for p in q),2))
