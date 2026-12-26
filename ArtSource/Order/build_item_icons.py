"""Render smooth original item pictograms for the existing inventory enum."""
import bpy, math, os, random
from mathutils import Vector
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT=os.path.join(ROOT,'Unity','Assets','Lostshard','UI','Inventory','Icons');os.makedirs(OUT,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
colors={'wood':(.42,.23,.10,1),'cut':(.72,.48,.25,1),'stone':(.43,.49,.51,1),'iron':(.55,.65,.70,1),
        'copper':(.72,.34,.14,1),'gold':(.88,.60,.20,1),'leaf':(.21,.46,.16,1),'red':(.65,.13,.13,1),
        'purple':(.44,.22,.67,1),'paper':(.88,.81,.60,1),'blue':(.22,.53,.65,1),'coal':(.11,.13,.16,1)}
M={}
for n,c in colors.items():m=bpy.data.materials.new(n);m.diffuse_color=c;M[n]=m
def finish(o,c):
    o.data.materials.append(M[c]);return o
def cube(loc,scale,c,bevel=.06):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new('Soft edge','BEVEL');b.width=bevel;b.segments=3
    bpy.ops.object.modifier_apply(modifier=b.name)
    return finish(o,c)
def ball(loc,scale,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,location=loc);o=bpy.context.object;o.scale=scale
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,c)
def rod(a,b,r,c,r2=None):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=20,radius1=r,radius2=r if r2 is None else r2,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,c)
def line(points,r,c):
    cv=bpy.data.curves.new('Curved edge','CURVE');cv.dimensions='3D';cv.bevel_depth=r;cv.bevel_resolution=3
    s=cv.splines.new('POLY');s.points.add(len(points)-1)
    for p,v in zip(s.points,points):p.co=(*v,1)
    o=bpy.data.objects.new('Curve',cv);bpy.context.collection.objects.link(o);cv.materials.append(M[c]);return o
def rock(c):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=.45,location=(0,0,.55));o=bpy.context.object;o.scale=(1,.8,.85)
    for p in o.data.polygons:p.use_smooth=True
    return finish(o,c)
def tool(name):
    material='wood' if name.startswith('Wooden') else 'copper' if name.startswith('Copper') else 'stone'
    rod((-.12,0,.05),(.12,0,1.10),.055,'wood')
    if 'Axe' in name:
        o=cube((.25,0,.92),(.55,.16,.42),material,.10);o.rotation_euler.y=-.18
        rod((-.08,0,.82),(.12,0,.82),.073,'gold')
    else:
        line([(-.48,0,.79),(-.30,0,1.0),(.1,0,1.06),(.43,0,.95),(.55,0,.74)],.085,material)
def make(name):
    if name=='Timber':
        for x,y in ((-.2,-.12),(.20,-.12),(0,.19)):
            rod((x,y,.18),(x,y,1.0),.19,'wood');rod((x,y,1.0),(x,y,1.035),.16,'cut')
    elif name=='Planks':
        for i in range(3):
            o=cube((-.1+i*.12,-.15+i*.14,.32+i*.18),(.85,.26,.13),'cut',.035);o.rotation_euler.z=.15
    elif name in ('Stone','Coal','Clay','Copper','Iron','Embers'):
        c={'Stone':'stone','Coal':'coal','Clay':'red','Copper':'copper','Iron':'iron','Embers':'red'}[name];rock(c)
        if name in ('Copper','Iron','Embers'):
            for p in ((-.23,-.26,.55),(.14,-.31,.61),(.15,-.13,.86)):ball(p,(.12,.10,.09),'gold' if name=='Embers' else c)
    elif name in ('StoneBlocks','Terracotta','GlassBlocks'):
        cube((0,0,.55),(.72,.65,.72),'stone' if name=='StoneBlocks' else 'red' if name=='Terracotta' else 'blue',.1)
        if name=='StoneBlocks':cube((0,-.337,.55),(.73,.018,.035),'iron',.01)
    elif name=='Sticks':
        for i in range(3):rod((-.28+i*.2,-.05*i,.1),(-.12+i*.18,.04*i,1.02),.045,'wood')
    elif name=='Berries':
        for x,z in ((-.2,.36),(.19,.4),(0,.68)):ball((x,0,z),(.23,.22,.23),'red')
        ball((.1,0,.92),(.30,.09,.09),'leaf')
    elif name in ('RawMeat','CookedMeat'):
        ball((0,0,.6),(.45,.23,.34),'red' if name=='RawMeat' else 'wood');rod((.15,0,.4),(.40,0,.12),.07,'paper')
    elif name=='Stew':
        ball((0,0,.42),(.48,.43,.26),'wood');rod((0,0,.42),(0,0,.6),.4,'gold')
        for x,y in ((-.15,-.12),(.17,.1),(.12,-.18)):ball((x,y,.63),(.10,.08,.06),'leaf')
    elif name in ('RuneDust','Petals','Feathers'):
        if name=='Feathers':
            rod((-.25,0,.05),(.22,0,1.0),.018,'gold')
            for i in range(8):
                z=.22+i*.09;x=-.2+i*.05;line([(x-.20,0,z-.05),(x,0,z+.03),(x+.18,0,z+.12)],.045,'paper')
        elif name=='Petals':
            for i in range(5):a=math.tau*i/5;ball((math.cos(a)*.28,math.sin(a)*.28,.55),(.21,.21,.09),'purple')
            ball((0,0,.64),(.13,.13,.08),'gold')
        else:
            cube((0,0,.45),(.50,.36,.48),'purple',.14);rod((0,0,.65),(0,0,.88),.15,'gold')
    elif name=='Doors':
        cube((0,0,.58),(.65,.12,1.0),'wood',.09)
        for x in (-.2,0,.2):cube((x,-.07,.58),(.02,.02,.84),'cut',.008)
        ball((.2,-.13,.53),(.055,.04,.055),'gold')
    elif name=='Chests':
        cube((0,0,.35),(.82,.55,.44),'wood',.08);ball((0,0,.61),(.42,.29,.19),'cut')
        for x in (-.27,.27):cube((x,-.285,.40),(.08,.035,.48),'gold',.02)
        cube((0,-.30,.43),(.12,.04,.16),'gold',.02)
    elif name=='Campfires':
        for i in range(8):a=math.tau*i/8;ball((.40*math.cos(a),.40*math.sin(a),.18),(.15,.14,.12),'stone')
        rod((-.35,0,.22),(.35,0,.22),.09,'wood');rod((0,-.3,.24),(0,.3,.24),.09,'wood')
        rod((0,0,.3),(0,0,.95),.23,'gold',.02);rod((.16,0,.3),(.20,0,.75),.14,'red',0)
    elif name=='Arrows':
        for x in (-.12,.12):rod((x,0,.1),(x,0,1.0),.022,'wood');rod((x,0,1.0),(x,0,1.2),.09,'iron',0)
    elif name in ('RawFish','CookedFish'):
        c='blue' if name=='RawFish' else 'wood';ball((0,0,.6),(.43,.17,.23),c)
        rod((-.5,0,.6),(-.25,0,.6),.20,c,0);ball((.27,-.14,.65),(.035,.02,.035),'coal')
    elif name.endswith('Axe') or name.endswith('Pick'):tool(name)
    elif name.endswith('Sword'):
        c='cut' if name.startswith('Wooden') else 'iron'
        rod((0,0,.05),(0,0,.35),.065,'wood');cube((0,0,.38),(.43,.12,.08),'gold',.035)
        cube((0,0,.76),(.14,.07,.72),c,.035);rod((0,0,1.1),(0,0,1.29),.075,c,0)
    elif name in ('Bow','FishingRod'):
        if name=='Bow':
            pts=[(.4*math.sin(math.pi*i/24),0,.12+i/24) for i in range(25)];line(pts,.045,'wood');line([pts[0],pts[-1]],.01,'paper')
        else:line([(-.3,0,.05),(-.17,0,.45),(.05,0,.95),(.22,0,1.22)],.03,'wood');line([(.22,0,1.22),(.4,0,.25)],.008,'paper')
    elif name.endswith('Scroll'):
        cube((0,0,.6),(.62,.07,.68),'paper',.07)
        for z in (.23,.97):rod((-.37,0,z),(.37,0,z),.075,'paper')
        cube((0,-.05,.6),(.18,.03,.22),'blue' if name=='LightScroll' else 'purple',.035)
    elif name=='Armor':
        ball((0,0,.57),(.39,.18,.44),'iron')
        for x in (-.37,.37):ball((x,0,.88),(.19,.20,.15),'iron')
        cube((0,-.18,.56),(.07,.03,.65),'gold',.02)

names='Timber Planks Stone StoneBlocks Sticks Berries RawMeat CookedMeat Stew Copper Iron Coal GlassBlocks RuneDust Feathers Petals Embers Doors Chests Campfires Arrows RawFish CookedFish Clay Terracotta WoodenAxe StoneAxe WoodenPick StonePick CopperPick WoodenSword StoneSword Bow FishingRod LightScroll ScreechScroll GateScroll MendScroll Armor'.split()
scene=bpy.context.scene;scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL'
scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True;scene.display.shading.cavity_type='BOTH'
scene.render.film_transparent=True;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
scene.render.resolution_x=256;scene.render.resolution_y=256;scene.render.resolution_percentage=100
for name in names:
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    make(name)
    bpy.ops.object.camera_add(location=(2.2,-4,2.4));cam=bpy.context.object
    cam.rotation_euler=(Vector((0,0,.62))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=1.65;scene.camera=cam
    scene.render.filepath=os.path.join(OUT,name+'.png');bpy.ops.render.render(write_still=True)
print('ITEM_ICONS_COMPLETE',len(names))
