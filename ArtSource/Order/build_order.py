"""Authored Order kit. Source FBX outline is retained; every added piece stays editable.
Run with Blender 4.4 --background --python ArtSource/Order/build_order.py.
"""
import bpy, bmesh, math, os, json, struct, random
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT=os.path.join(ROOT,'Unity','Assets','Lostshard','Art','Order')
os.makedirs(OUT,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(317)
CX,CZ,G=2.5,44.3,.72
M={}; solids=[]; groups={}
colors={'Limestone':(.63,.66,.61,1),'Pale trim':(.83,.80,.67,1),'Blue enamel':(.055,.22,.40,1),
        'Slate roof':(.10,.20,.25,1),'Warm timber':(.28,.16,.075,1),'Plaster':(.79,.72,.55,1),
        'Gold':(.78,.49,.13,1),'Terracotta':(.50,.20,.105,1),'Garden':(.19,.34,.13,1),
        'Water':(.08,.39,.52,1),'Dark iron':(.08,.11,.12,1),'Window':(.22,.51,.56,1)}
for name,color in colors.items():
    m=bpy.data.materials.new(name);m.diffuse_color=color;m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=color
    bs.inputs['Roughness'].default_value=.72 if name!='Gold' else .3
    bs.inputs['Metallic'].default_value=.7 if name in ('Gold','Dark iron') else 0
    M[name]=m
def group(name):
    if name not in groups:
        o=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(o);groups[name]=o
    return groups[name]
def finish(o,name,mat,grp,solid=False,bevel=0):
    o.name=name;o.parent=group(grp);o.data.materials.clear();o.data.materials.append(M[mat])
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    if bevel:
        b=o.modifiers.new('Soft crafted edges','BEVEL');b.width=bevel;b.segments=3
        bpy.ops.object.modifier_apply(modifier=b.name)
        n=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');n.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=n.name)
    if solid: solids.append(o)
    return o
def box(name,x,z,h,w,d,t,mat='Limestone',grp='Architecture',solid=True,bevel=.06,yaw=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,-z,h+t/2));o=bpy.context.object
    o.dimensions=(w,d,t);o.rotation_euler.z=-yaw
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,mat,grp,solid,bevel)
def cylinder(name,x,z,h,r,t,mat='Limestone',grp='Architecture',solid=True,r2=None):
    bpy.ops.mesh.primitive_cone_add(vertices=32,radius1=r,radius2=r if r2 is None else r2,depth=t,location=(x,-z,h+t/2))
    o=bpy.context.object
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,name,mat,grp,solid,.035)
def mesh(name,verts,faces,mat,grp,solid=False,bevel=0):
    data=bpy.data.meshes.new(name);data.from_pydata([(x,-z,h) for x,z,h in verts],[],faces);data.update()
    bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if any(not e.is_manifold for e in bm.edges) and sum(f.normal.z*f.calc_area() for f in bm.faces)<0:
        bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    bm.to_mesh(data);bm.free();data.update()
    o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o)
    return finish(o,name,mat,grp,solid,bevel)
def tube(name,points,r,mat,grp):
    c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=2;c.bevel_depth=r;c.bevel_resolution=3
    s=c.splines.new('POLY');s.points.add(len(points)-1)
    for p,(x,z,h) in zip(s.points,points):p.co=(x,-z,h,1)
    o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);o.parent=group(grp);c.materials.append(M[mat]);return o
def path(name,points,width,mat='Pale trim'):
    vs=[]
    for i,(x,z) in enumerate(points):
        p0=Vector(points[max(0,i-1)]);p1=Vector(points[min(len(points)-1,i+1)])
        tangent=(p1-p0).normalized();normal=Vector((-tangent.y,tangent.x))*width/2
        vs.extend([(x+normal.x,z+normal.y,G+.025),(x-normal.x,z-normal.y,G+.025)])
    return mesh(name,vs,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(points)-1)],mat,'Paths')
def roof(name,x,z,w,d,h,rise,mat,grp):
    # Soft eaves and a clean continuous ridge, not stacked blocks.
    vs=[];n=20
    for iz in (-1,1):
        for i in range(n+1):
            u=-1+2*i/n;vs.append((x+u*w/2,z+iz*d/2,h+rise*(1-abs(u)**1.15)-.18*abs(u)**8))
    faces=[(i,i+1,n+2+i,n+1+i) for i in range(n)]
    o=mesh(name,vs,faces,mat,grp)
    b=o.modifiers.new('Roof thickness','SOLIDIFY');b.thickness=.18
    bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=b.name)
    b=o.modifiers.new('Rounded eaves','BEVEL');b.width=.07;b.segments=3;bpy.ops.object.modifier_apply(modifier=b.name)
    solids.append(o)
    for p in o.data.polygons:p.use_smooth=True
    return o
def text(name,body,x,z,h,size,mat='Gold',grp='Signs',yaw=0):
    c=bpy.data.curves.new(name,'FONT');c.body=body;c.size=size;c.align_x='CENTER';c.align_y='CENTER';c.extrude=.018;c.bevel_depth=.006
    o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);o.location=(x,-z,h)
    o.rotation_euler=(math.pi/2,0,-yaw);o.parent=group(grp);c.materials.append(M[mat]);return o
def sphere(name,x,z,h,scale,mat='Garden',grp='Gardens'):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=1,location=(x,-z,h));o=bpy.context.object;o.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,name,mat,grp)

# Retain the user's original wall geometry and proportions in plan.
bpy.ops.import_scene.fbx(filepath=r'C:\Users\User\Desktop\Order.fbx')
wall=[o for o in bpy.context.selected_objects if o.type=='MESH'][0]
bpy.context.view_layer.objects.active=wall
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for v in wall.data.vertices:
    v.co.x=v.co.x*.20+CX;v.co.y=v.co.y*.20-CZ;v.co.z=v.co.z*.40+G
wall.data.update()
finish(wall,'Order perimeter - supplied outline','Limestone','Perimeter',True)
wall.data.materials.append(M['Pale trim']);wall.data.materials.append(M['Slate roof'])
for p in wall.data.polygons:
    center=p.center
    p.material_index=1 if center.z>G+7.3 or center.z<G+.45 else 0
    if abs(p.normal.z)>.9 and center.z>G+7.8:p.material_index=2

# Bank: open classical front, broad shallow steps, gold spiral/coin landmark.
BX,BZ=-26.3456,38.9675
grp='Bank';floor=G+.42
for i in range(4):box('Bank approach step %02d'%i,BX+5.5-i*.55,BZ,G+i*.105,1.15,9.6-i*.15,.105,'Pale trim',grp)
box('Bank floor',BX,BZ,G,8.4,9.4,.42,'Limestone',grp)
box('Bank rear wall',BX-4.0,BZ,floor,.35,8.8,4.35,'Limestone',grp)
for side in (-1,1):
    box('Bank side wall',BX,BZ+side*4.25,floor,8.1,.3,4.35,'Limestone',grp)
    for offset in (-3.1,-1.04,1.04,3.1):
        x,z=BX+4.05,BZ+offset
        cylinder('Bank column foot',x,z,floor,.34,.20,'Pale trim',grp)
        cylinder('Bank tapered column',x,z,floor+.2,.235,3.55,'Pale trim',grp,r2=.19)
        cylinder('Bank capital',x,z,floor+3.75,.34,.20,'Pale trim',grp)
box('Bank entablature',BX+4.05,BZ,floor+3.95,.68,9.7,.38,'Pale trim',grp)
box('Bank roof deck',BX,BZ,floor+4.35,9.0,10.0,.26,'Pale trim',grp)
# Shallow hipped roof as one smooth formed surface.
v=[(BX-4.5,BZ-5,floor+4.61),(BX+4.5,BZ-5,floor+4.61),(BX+4.5,BZ+5,floor+4.61),(BX-4.5,BZ+5,floor+4.61),(BX-2.5,BZ-3,floor+6.0),(BX+2.5,BZ-3,floor+6.0),(BX+2.5,BZ+3,floor+6.0),(BX-2.5,BZ+3,floor+6.0)]
mesh('Bank hipped roof',v,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],'Slate roof',grp)
for offset in (-2.48,0,2.48):box('Teller counter',BX,BZ-offset,floor, .55,1.78,.95,'Warm timber',grp)
cylinder('Bank emblem pedestal',BX,BZ,floor+6,.38,.4,'Pale trim',grp)
# Upright coin ring, facing the front (+X).
points=[(BX,BZ+math.cos(a)*1.05,floor+7.5+math.sin(a)*1.05) for a in [math.tau*i/64 for i in range(65)]]
tube('Bank gold coin',points,.13,'Gold',grp)
text('Bank sign','BANK',BX+4.43,BZ,floor+3.3,.38,'Gold',grp,yaw=-math.pi/2)
tube('Gold coin spiral',[(BX+.03,BZ+(.12+.65*i/90)*math.cos(i/90*math.tau*1.6),floor+7.5+(.12+.65*i/90)*math.sin(i/90*math.tau*1.6)) for i in range(91)],.065,'Gold',grp)

# Timber spawn house, upper balcony and stair fit the existing spawn coordinates.
SX,SZ=21.9208,21.153
grp='Spawn house';upper=G+2.33;front=SZ+4.5
box('Spawn foundation',SX,SZ,G-.15,7.1,9.4,.25,'Limestone',grp)
for side in (-1,1):
    box('Spawn plaster side',SX+side*3.195,SZ,G,.26,9.0,5.15,'Plaster',grp)
    box('Spawn front side',SX+side*2.24,front,G,2.17,.26,5.15,'Plaster',grp)
box('Spawn rear wall',SX,SZ-4.37,G,6.65,.26,5.15,'Plaster',grp)
box('Upper reception floor',SX,SZ,upper-.16,6.65,9,.16,'Warm timber',grp)
for x in (SX-3.3,SX+3.3):
    for z in (SZ-4.5,SZ,SZ+4.5):box('Timber post',x,z,G,.26,.26,5.30,'Warm timber',grp)
for h in (G+.12,upper,G+5.1):
    for x in (SX-3.3,SX+3.3):box('Side timber course',x,SZ,h,.26,9.2,.2,'Warm timber',grp,False)
    box('Front timber course',SX,front,h,7,.26,.2,'Warm timber',grp,False)
roof('Spawn curved roof',SX,SZ,7.6,10.2,G+5.15,1.65,'Warm timber',grp)
for side in (-1,1):box('Reception balcony',SX+side*2.42,front+1.05,upper-.16,2.06,2.3,.16,'Warm timber',grp)
for i in range(11):
    top=G+2.33*(i+1)/11;z=front+5.44-(i+.5)*5.44/11
    box('Welcome stair %02d'%i,SX,z,G,2.66,5.44/11+.015,top-G,'Warm timber',grp,True,.025)
for side in (-1,1):
    points=[]
    for i in range(7):
        t=i/6;z=front+5.44*(1-t);h=G+2.33*t
        cylinder('Welcome stair post',SX+side*1.33,z,h,.055,.9,'Warm timber',grp,False)
        points.append((SX+side*1.33,z,h+.9))
    tube('Welcome stair handrail',points,.055,'Warm timber',grp)
    tube('Balcony rail',[(SX+side*3.3,front+.1,upper+.9),(SX+side*3.3,front+2.1,upper+.9),(SX+side*1.4,front+2.1,upper+.9)],.065,'Warm timber',grp)
for x in (SX-2.2,SX+2.2):
    box('Reception window surround',x,front+.16,upper+.75,1.05,.12,1.2,'Warm timber',grp,False)
    box('Reception window',x,front+.23,upper+.85,.83,.05,.96,'Window',grp,False,.08)
text('Welcome sign','WELCOME',SX,front+.22,G+4.8,.36,'Gold',grp)

# Dual spiral and a supported, planted upper garden.
grp='Central garden';GH=G+13.88
cylinder('Fountain base',CX,CZ,G,1.4,.36,'Limestone',grp)
cylinder('Fountain basin',CX,CZ,G+.36,1.15,.25,'Pale trim',grp)
cylinder('Fountain water',CX,CZ,G+.58,1.02,.035,'Water',grp,False)
for a in [math.tau*i/8 for i in range(8)]:
    x,z=CX+7.0*math.cos(a),CZ+7.0*math.sin(a)
    cylinder('Garden pier foot',x,z,G,.56,.35,'Pale trim',grp)
    cylinder('Garden tapered pier',x,z,G+.35,.32,13.5,'Limestone',grp,r2=.24)
    cylinder('Garden pier capital',x,z,GH-.35,.62,.35,'Pale trim',grp)
# Continuous terrace annulus.
verts=[];N=128
for i in range(N):
    a=math.tau*i/N
    for r,h in ((5.3,GH-.25),(8.1,GH-.25),(5.3,GH),(8.1,GH)):
        verts.append((CX+r*math.cos(a),CZ+r*math.sin(a),h))
faces=[]
for i in range(N):
    j=(i+1)%N
    faces.extend([(4*i+2,4*i+3,4*j+3,4*j+2),(4*i,4*j,4*j+1,4*i+1),(4*i,4*i+2,4*j+2,4*j),(4*i+1,4*j+1,4*j+3,4*i+3)])
mesh('Upper garden terrace',verts,faces,'Pale trim',grp,True,.025)
for dark in (False,True):
    vs=[];fs=[];steps=192
    for i in range(steps+1):
        a=-math.pi/2+(math.pi if dark else 0)+math.tau*3*i/steps;h=G+(GH-G)*i/steps
        for r in (1.21,3.10):vs.append((CX+r*math.cos(a),CZ+r*math.sin(a),h))
    for i in range(steps):fs.append((2*i,2*i+1,2*i+3,2*i+2))
    o=mesh('Dark spiral' if dark else 'Light spiral',vs,fs,'Slate roof' if dark else 'Pale trim',grp)
    bpy.context.view_layer.objects.active=o;m=o.modifiers.new('Spiral slab','SOLIDIFY');m.thickness=.18;bpy.ops.object.modifier_apply(modifier=m.name);solids.append(o)
    tube('Spiral handrail',[(CX+3.12*math.cos(-math.pi/2+(math.pi if dark else 0)+math.tau*3*i/steps),CZ+3.12*math.sin(-math.pi/2+(math.pi if dark else 0)+math.tau*3*i/steps),G+(GH-G)*i/steps+.85) for i in range(steps+1)],.045,'Gold',grp)
    # Walkable landing connects the final turn to the garden ring.
    box('Upper spiral landing',CX,CZ+(-4.05 if not dark else 4.05),GH-.2,1.9,4.2,.2,'Pale trim',grp)
for i in range(32):
    a=math.tau*i/32
    sphere('Terrace evergreen',CX+7.55*math.cos(a),CZ+7.55*math.sin(a),GH+.35,(.55,.55,.40),'Garden',grp)
    if i%4==0:cylinder('Garden balustrade post',CX+8*math.cos(a),CZ+8*math.sin(a),GH,.08,.9,'Pale trim',grp,False)
tube('Garden outer rail',[(CX+8*math.cos(math.tau*i/128),CZ+8*math.sin(math.tau*i/128),GH+.9) for i in range(129)],.055,'Gold',grp)

# Low garden ring and broad paths to the four arched corner gates.
path('Garden promenade',[(CX+11*math.cos(math.tau*i/128),CZ+11*math.sin(math.tau*i/128)) for i in range(129)],2.8)
for sx,sz in ((-1,-1),(-1,1),(1,1),(1,-1)):
    path('Gate approach',[(CX+sx*(9+i*.90),CZ+sz*(9+i*.90)) for i in range(32)],3.0)
    x,z=CX+sx*36.8,CZ+sz*36.8
    # Blue heraldic cloth above each existing arch.
    box('Gate enamel crest',x,z,G+4.7,2.6,.16,1.2,'Blue enamel','Perimeter',False,.15,yaw=math.atan2(sx,sz))
path('Bank approach',[(CX-11,CZ),(BX+6,CZ),(BX+6,BZ)],3.6)
path('Welcome approach',[(CX+8,CZ-8),(SX,front+6)],3.3)

# Market stalls retain the original authoritative vendor coordinates.
vendors=[('David',-17,60.3),('Harry',9.7624,64.986),('Chuck',-10.9232,67.0757),('Stewie',22.1452,63.7592)]
for name,x,z in vendors:
    grp='Market'
    box(name+' counter',x,z-.81,G,1.65,.65,.92,'Warm timber',grp)
    for side in (-1,1):cylinder(name+' canopy post',x+side*.82,z,G,.065,2.5,'Warm timber',grp)
    roof(name+' awning',x,z,2.0,2.3,G+2.3,.35,'Blue enamel' if name!='Stewie' else 'Terracotta',grp)
    text(name+' sign',name,x,z-1.2,G+1.65,.22,'Gold',grp)
    path(name+' path',[(x,z-1.6),(x,CZ+12)],1.8)

# Magic shop on a softened rock plinth, with a red conical roof.
MX,MZ=-20,66
grp='Magic shop'
for i in range(9):
    a=math.tau*i/9;r=3.5
    sphere('Magic shop rock',MX+r*math.cos(a),MZ+r*math.sin(a),G+.8,(2.1,1.8,1.4),'Limestone',grp)
cylinder('Magic shop floor',MX,MZ,G,3.05,1.8,'Limestone',grp)
for level,base,height in [(0,G+1.8,2.45),(1,G+4.25,2.35)]:
    for i in range(48):
        a,b=math.tau*i/48,math.tau*(i+1)/48;mid=(a+b)/2
        if level==0 and math.sin(mid)<-.9 and abs(math.cos(mid))<.45:continue
        vs=[]
        for h in (base,base+height):
            for r,t in ((2.16,a),(2.4,a),(2.4,b),(2.16,b)):vs.append((MX+r*math.cos(t),MZ+r*math.sin(t),h))
        mesh('Arcanist curved wall',vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'Plaster',grp,True)
for i in range(6):
    top=G+1.8*(i+1)/6
    box('Arcanist step',MX,MZ-6.4+(i+.5)*.6,G,2.1,.62,top-G,'Limestone',grp,True,.035)
cylinder('Tower roof eave',MX,MZ,G+6.6,2.9,.28,'Warm timber',grp)
cylinder('Red witch roof',MX,MZ,G+6.88,2.95,3.5,'Terracotta',grp,r2=.18)
for a in (0,math.pi/2,math.pi,math.pi*1.5):
    x,z=MX+2.35*math.cos(a),MZ+2.35*math.sin(a)
    box('Tower window',x,z,G+3.7,.7,.18,1.3,'Window',grp,False,.15,yaw=-a)
text('Arcanist sign','ARCANIST',MX,MZ-2.65,G+2.65,.32,'Gold',grp)
path('Arcanist approach',[(MX,MZ-4),(MX,CZ+13)],2.3)

# Lamps, soft planter beds and a pond by the reception house.
for i in range(12):
    a=math.tau*i/12;x,z=CX+12.8*math.cos(a),CZ+12.8*math.sin(a)
    cylinder('Promenade lamp foot',x,z,G,.24,.20,'Pale trim','Street furniture',False)
    cylinder('Promenade lamp',x,z,G+.2,.055,2.2,'Dark iron','Street furniture',False)
    sphere('Lamp glass',x,z,G+2.5,(.20,.20,.30),'Gold','Street furniture')
for x,z in [(-16,24),(-16,53),(14,35),(27,48),(0,73),(29,61),(-30,57),(6,21)]:
    cylinder('Round planter',x,z,G,1.5,.25,'Pale trim','Gardens',False)
    sphere('Rounded shrub',x,z,G+.65,(1.35,1.35,.70))
    for j in range(5):
        a=math.tau*j/5;sphere('Garden flower',x+math.cos(a),z+math.sin(a),G+.85,(.15,.15,.12),'Terracotta')
cylinder('Welcome pond stone lip',SX-7.5,SZ,G-.05,3.4,.20,'Pale trim','Gardens',False)
cylinder('Welcome pond',SX-7.5,SZ,G+.16,3.12,.03,'Water','Gardens',False)
box('Order workbench top',.75,17.85,G+.85,2.1,1.15,.18,'Warm timber','Workbench')
for dx in (-.82,.82):
    for dz in (-.4,.4):box('Workbench leg',.75+dx,17.85+dz,G,.16,.16,.85,'Warm timber','Workbench')
box('Workbench vise',1.3,17.85,G+1.03,.35,.3,.22,'Dark iron','Workbench',False)
path('Workbench approach',[(.75,17),(CX,CZ-11)],2.1)

# A compact reusable residential kit fills the perimeter without voxel façades.
for hx,hz,angle in [(-27,18,0),(-28,77,math.pi),(-3,80,math.pi),(28,77,math.pi),(35,43,-math.pi/2)]:
    grp='Town houses';w,d=6.0,6.5;front=hz-3.25
    box('Townhouse stone sill',hx,hz,G-.05,w+.35,d+.35,.28,'Limestone',grp)
    for side in (-1,1):box('Townhouse side',hx+side*(w/2-.13),hz,G+.2,.26,d,3.6,'Plaster',grp)
    box('Townhouse rear',hx,hz+d/2-.13,G+.2,w,.26,3.6,'Plaster',grp)
    for side in (-1,1):box('Townhouse doorway side',hx+side*1.95,front,G+.2,2.1,.26,3.6,'Plaster',grp)
    box('Townhouse lintel',hx,front,G+2.7,1.8,.28,1.1,'Warm timber',grp)
    for dx in (-3,3):
        for dz in (-3.25,3.25):box('Townhouse oak post',hx+dx,hz+dz,G+.2,.24,.24,3.7,'Warm timber',grp)
    for h in (G+.25,G+2.7,G+3.8):box('Townhouse crossbeam',hx,front-.06,h,6.3,.22,.16,'Warm timber',grp,False)
    roof('Townhouse swept roof',hx,hz,6.9,7.4,G+3.8,1.9,'Slate roof',grp)
    for dx in (-2.1,2.1):
        box('Townhouse window surround',hx+dx,front-.18,G+1.1,1,.12,1.25,'Warm timber',grp,False)
        box('Townhouse glass',hx+dx,front-.26,G+1.2,.8,.05,1.05,'Window',grp,False,.08)
    path('Townhouse access',[(hx,front-1),(hx,front-4)],1.9)

# Compact collision occupancy generated from the actual solid authored meshes.
# A column has 80 quarter-metre vertical cells (20m), stored in ten bytes.
STEP=.25;X0=CX-47;Z0=CZ-47;NX=NZ=376;Y0=.5;NY=80
columns=[0]*(NX*NZ)
deps=bpy.context.evaluated_depsgraph_get()
for o in solids:
    evaluated=o.evaluated_get(deps);data=evaluated.to_mesh()
    if not data.polygons:evaluated.to_mesh_clear();continue
    vs=[evaluated.matrix_world@v.co for v in data.vertices];faces=[tuple(p.vertices) for p in data.polygons]
    bvh=BVHTree.FromPolygons(vs,faces,all_triangles=False,epsilon=.0001)
    xmin,xmax=min(v.x for v in vs),max(v.x for v in vs)
    zmin,zmax=min(-v.y for v in vs),max(-v.y for v in vs)
    for ix in range(max(0,int((xmin-X0)/STEP)-1),min(NX,int((xmax-X0)/STEP)+2)):
        for iz in range(max(0,int((zmin-Z0)/STEP)-1),min(NZ,int((zmax-Z0)/STEP)+2)):
            x,z=X0+(ix+.5)*STEP,Z0+(iz+.5)*STEP
            origin=Vector((x,-z,-1));heights=[]
            for _ in range(30):
                hit,normal,index,dist=bvh.ray_cast(origin,Vector((0,0,1)),30)
                if hit is None:break
                heights.append(hit.z);origin=hit+Vector((0,0,.001))
            for j in range(0,len(heights)-1,2):
                low,high=heights[j:j+2]
                a=max(0,math.floor((low-Y0)/STEP));b=min(NY-1,math.floor((high-Y0)/STEP))
                if b>=a:columns[ix*NZ+iz]|=((1<<(b-a+1))-1)<<a
    evaluated.to_mesh_clear()
collision_path=os.path.join(ROOT,'protocol','Assets','order-authored-collision.bin')
with open(collision_path,'wb') as f:
    f.write(struct.pack('<4sffffiii',b'ORD1',X0,Z0,Y0,STEP,NX,NZ,NY))
    for bits in columns:f.write(bits.to_bytes(10,'little'))
with open(os.path.join(os.path.dirname(__file__),'layout.json'),'w') as f:
    json.dump({'center':[CX,CZ],'ground':G,'bank':[BX,BZ],'spawn':[SX,upper,SZ+1.88],
               'outlineScale':[.2,.4,.2],'collisionStep':STEP,'solidNames':[o.name for o in solids],
               'meshObjects':len([o for o in bpy.context.scene.objects if o.type=='MESH'])},f,indent=2)

# Export model and Blender source. Font signs are converted for dependable Unity import.
for o in list(bpy.context.scene.objects):
    if o.type in ('FONT','CURVE'):
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH')
bpy.ops.object.select_all(action='SELECT')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'Order Authored.blend'))
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,'Order Authored.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,add_leaf_bones=False,bake_anim=False)
print('ORDER_BUILD_COMPLETE',len(solids),'solids',len(groups),'groups',os.path.getsize(collision_path),'collision bytes')
