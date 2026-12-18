"""Blender 5.3 background build for the three original AllTheGunz carbine skins.
The shapes are stylized solid game props. Coordinates below are art grid units.
Run with --background --factory-startup --python-exit-code 1 --python build.py
"""
import bpy as b
import bmesh, random, math, sys
from mathutils import Vector
from pathlib import Path
from math import cos,sin,pi
out = Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version = 0
scene = b.context.scene
b.context.preferences.edit.use_global_undo = False
random.seed(824)

def finish(name, rgb, metallic=.42, rough=.42, glow=0, wood=False):
    mat=b.data.materials.new(name)
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    bs=nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=metallic
    bs.inputs['Roughness'].default_value=rough
    im=b.data.images.new(name, width=32,height=32,alpha=False)
    pixels=[]
    for y in range(32):
        phase=random.uniform(0,4)
        for x in range(32):
            if x%random.choice((3,4,6))==0: band=random.uniform(.86,1.14)
            grain=band+random.uniform(-.067,.067)
            if wood:
                grain*=1+.19*sin(2.4*y+1.3*sin(.26*x+0.14*y)+phase*.12)
            elif random.random()<.025: grain*=1.33
            pixels.extend([max(0,min(1,c*grain/255)) for c in rgb]+[1])
    im.pixels[:]=pixels
    im.filepath_raw=str(out/(name+'.png'))
    im.file_format='PNG'
    im.save()
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=im
    tex.interpolation='Closest'
    nodes.active=tex
    mat.node_tree.links.new(tex.outputs[0],bs.inputs['Base Color'])
    if glow:
        mat.node_tree.links.new(tex.outputs[0],bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=glow
    mat.diffuse_color=tuple((c/255)**2.2 for c in rgb)+(1,)
    return mat

black=finish('Coal',(30,34,42),.18,.55)
iron=finish('BluedIron',(64,77,93),.64,.36)
silver=finish('Nickel',(148,161,175),.74,.31)
green=finish('Lichen',(112,124,87),.2,.56)
brass=finish('OldGold',(225,154,66),.72,.32)
oak=finish('Heartwood',(157,69,37),.1,.53,wood=True)
wrap=finish('Rawhide',(94,41,28),.08,.72,wood=True)
ice=finish('Ivory',(213,223,220),.32,.4)
navy=finish('Indigo',(45,69,104),.55,.34)
fire=finish('Cinder',(255,109,13),.12,.27,2.8)
blue=finish('Wisp',(32,233,255),.14,.3,2.3)
red=finish('Vermilion',(199,56,25),.22)
unit=.01
titles=['Ironwatch','Emberfall','Mistveil']
models=[]
counts=[]
# Assemble by material inside animation groups. Transfer side-view patterns to
# both faces; each face has a separate set of UVs and flat normals.
def geo(v,f,mat):
    vs,fs=batches.setdefault((group,mat),([],[]))
    base=len(vs)
    vs.extend(v)
    fs.extend([[base+i for i in face] for face in f])

def skin(n):
    return [list(range(n)),list(reversed(range(n,2*n)))]+[
        [i,(i+1)%n,(i+1)%n+n,i+n] for i in range(n)]

def panel(poly,width,mat,x=0):
    geo([(x+side*width/2,y,z) for side in (-1,1) for y,z in poly],skin(len(poly)),mat)

def box(y,z,l,h,w,mat,x=0,cut=0):
    a,b=y-l/2,y+l/2
    c,d=z-h/2,z+h/2
    k=min(cut,l*.48,h*.48)
    poly=[(a,c),(b,c),(b,d),(a,d)] if not k else [
         (a+k,c),(b-k,c),(b,c+k),(b,d-k),(b-k,d),(a+k,d),(a,d-k),(a,c+k)]
    panel(poly,w,mat,x)

def tube(y,z,l,r,mat,n=8,end=None):
    points=[]
    for yy,rad in [(y-l/2,r),(y+l/2,r if end is None else end)]:
        for i in range(n):
            a=(i+.5)*2*pi/n
            points.append((rad*cos(a),yy,z+rad*sin(a)))
    geo(points,skin(n),mat)

def stroke(a,b,t,w,mat,x=0):
    dy,dz=b[0]-a[0],b[1]-a[1]
    scale=.5*t/math.hypot(dy,dz)
    yy,zz=dz*scale,-dy*scale
    panel([(a[0]+yy,a[1]+zz),(b[0]+yy,b[1]+zz),
           (b[0]-yy,b[1]-zz),(a[0]-yy,a[1]-zz)],w,mat,x)

def bolt(y,z,x,mat,r=.4):
    panel([(y+r*cos(i*pi/3),z+r*sin(i*pi/3)) for i in range(6)],.22,mat,x)

def seal(y,z,x,mat,scale=1):
    # A split diamond motif used on the Emberfall and Mistveil sets.
    for s in [-1,1]:
        stroke((y,z+1.5*scale),(y+s*1.1*scale,z),.27*scale,.16,mat,x)
        stroke((y+s*1.1*scale,z),(y,z-1.5*scale),.27*scale,.16,mat,x)
    bolt(y,z,x+.08*(1 if x>0 else -1),mat,.35*scale)

def common(k):
    global group
    body=[iron,black,navy][k]
    trim=[silver,brass,ice][k]
    grip=[black,wrap,black][k]
    group='Frame'
    # Main silhouette, raised receiver ridge and lower sculpted panels.
    panel([(-5,5.7),(-5,9.4),(-3.7,10.2),(16.7,10.2),(18,9),(18,5.5)],5.1,body)
    panel([(-4.6,6.5),(17,6.5),(16,1.1),(8.6,.3),(7,3.5),(.6,3.5),(-2.4,4.8)],4.55,body)
    box(6.2,10.25,22.6,.8,4,black,cut=.23)
    box(5.8,5.8,21.6,.54,5.32,black)
    box(-5.15,9.55,2.85,.78,5.8,iron,cut=.21)
    tube(-5.35,7.9,1.4,2.48,black)
    tube(-8.9,7.9,6.6,1.83,iron)
    tube(-6.7,7.9,.58,1.94,trim)
    # Sloping grip, enclosed guard, inset mag frame
    panel([(-1,4.4),(3.3,3.5),(1.9,1.4),(-.5,-6.7),(-5.4,-5.45),(-2,2)],3.55,grip)
    stroke((-5.45,-5.4),(-.32,-6.7),1,3.84,body)
    for j in range(4):
        y,z=-2.55+.46*j,-4.55+1.5*j
        stroke((y-1.92,z+.53),(y+1.97,z-.57),.65,3.76,oak if k==1 else iron)
    stroke((1.65,.02),(7.9,.02),.64,1.75,trim if k==1 else body)
    stroke((7.65,.03),(8.46,2.2),.7,1.75,body)
    stroke((4.75,3.5),(4.25,1.5),.78,.95,trim)
    stroke((4.2,1.46),(4.98,1.1),.43,.91,trim)
    stroke((8.44,.46),(16.44,1.12),.83,4.96,trim if k!=0 else black)
    for s in [-1,1]:
        box(6.8,8.1,9.65,1.85,.24,black,2.6*s,.4)
        box(7.85,8.15,6.42,1.04,.18,silver,2.77*s,.17)
        box(5.65,8.14,1.18,1.08,.17,iron,2.93*s)
        box(-1.8,7.9,2.45,2,.58,body,2.72*s,.55)
        for y,z in [(-3.7,8.7),(14.9,8.55),(1.3,4.74),(8.95,4.72)]:
            bolt(y,z,s*2.65,trim,.34)
        stroke((1.5,4.75),(3.6,5.03),.68,.49,black,s*2.65)
        box(8.46,4.37,1.67,.86,.55,trim,s*2.44,.22)
        box(12.68,3.34,5.16,2.75,.24,[green,wrap,ice][k],2.34*s,.45)
        if k==0:
            for j in range(3):
                stroke((11.3+j,2.6),(11.88+j,4.08),.45,.14,ice,2.51*s)
        else: seal(12.64,3.36,2.52*s,[red,fire,navy][k],.76)
    group='Magazine'
    panel([(8.96,1.6),(15.88,2),(16.75,-4),(19,-11.35),(12.38,-13.18),(10,-6.4)],3.67,[iron,wrap,navy][k])
    stroke((12.05,-13.1),(19.48,-11.16),1.12,4.09,black)
    for s in [-1,1]:
        for j in range(3):
            y=10.66+j*1.8
            stroke((y,-.42),(y+1,-5.38),.63,.24,black,1.9*s)
            stroke((y+1,-5.3),(y+2.96,-11.12+j*.48),.63,.24,black,1.9*s)
    stroke((11.57,-10.75),(18.65,-8.96),[1.6,1.45,2.4][k],4.16,[red,brass,ice][k])
    if k:
        stroke((11.15,-9.08),(18.1,-7.47),.35,4.18,fire if k==1 else blue)
    group='Frame'

def classic():
    panel([(-31,9.94),(-29.7,10.6),(-11.33,10.6),(-10,9.52),(-10,6.42),(-29.7,5.38)],5.27,green)
    panel([(-31,7),(-26,6),(-25.5,-1.25),(-29.5,-3.7),(-31,-3.7)],4.33,green)
    stroke((-27.6,-2.1),(-11.6,6.97),1.58,3.82,green)
    stroke((-21.5,1.75),(-15.72,4.86),1.04,4.3,black)
    box(-31.45,3.2,1.41,14.52,5.68,black,cut=.37)
    for s in [-1,1]:
        box(-20.6,8.37,15.4,1.47,.17,black,2.71*s,.44)
        box(-21,8.47,13.75,.5,.16,iron,2.81*s)
        bolt(-28.3,2.83,2.25*s,black,.96)
        bolt(-28.3,2.83,2.4*s,silver,.44)
    # Classic open carry handle and triangular sight.
    panel([(-4.5,10.5),(.33,10.5),(-.65,14.78),(-4.4,14.78)],2.97,iron)
    box(3.89,14.82,16.56,1.32,3.22,iron,cut=.34)
    panel([(10.6,14.43),(12.07,14.6),(15.22,10.54),(12.5,10.54)],2.62,iron)
    box(-2.71,15.74,2.84,1.69,3.57,black,cut=.34)
    for s in [-1,1]:
        bolt(-2.34,12.71,s*1.78,black,1.16)
        bolt(-2.34,12.71,s*1.95,silver,.62)
    tube(18.65,7.86,2.3,3.47,black)
    tube(27.62,7.86,16.5,3.43,green,10,2.91)
    for j in range(10):
        tube(20.7+1.53*j,7.86,.6,3.64-.046*j,black,10)
    tube(36.2,7.86,1.46,3.18,iron)
    stroke((36.1,9),(39.04,14.46),.97,1.18,iron)
    box(39.56,11.63,1.05,6.46,1.5,iron)
    box(39.52,14.82,1.91,.85,2.34,black)
    tube(44.73,7.86,16.63,1.1,iron)
    tube(39,7.86,3.8,1.66,black)
    tube(50.07,7.86,.88,1.32,silver)
    tube(53.15,7.86,4.98,1.64,black)
    tube(55.56,7.86,.63,1.71,iron)
    for x in [-1.56,1.56]: box(53.39,7.86,2.88,.49,.15,iron,x)

def rail(y,n,mat):
    for i in range(n): box(y+i*1.47,10.86,.92,.68,3.48,mat)

def ember():
    panel([(-30,10.3),(-28.63,11),(-12.8,10.65),(-9,9.32),(-9.3,6.1),(-18,4),(-27.63,-3.57),(-30,-3.57)],5.14,oak)
    box(-30.27,3.53,1.86,14.55,5.62,brass,cut=.6)
    for s in [-1,1]:
        panel([(-28.5,8.75),(-13,9),(-15.6,6.3),(-20.3,5),(-27.8,-.26)],.2,wrap,s*2.65)
        stroke((-28,9.22),(-12.5,9.43),.52,.17,brass,s*2.86)
        stroke((-27.94,-1),(-19.79,4.82),.56,.2,brass,s*2.83)
        seal(-24.77,5.23,s*2.83,fire,1.65)
        for j in range(3): stroke((-22+j*1.8,6.1),(-20.62+j*1.8,7.55),.38,.2,brass,s*2.84)
    for j in range(3): stroke((-15+j*1.56,5.3+j*.38),(-14+j*1.56,10.84),1.31,5.76,wrap)
    rail(-4,15,iron)
    box(4.23,11.72,10.8,1.23,4.5,brass,cut=.42)
    tube(4.21,13.71,9.84,2.23,black)
    for y in [.2,7.89]: tube(y,13.71,1.08,2.5,brass)
    tube(10,13.71,3.25,2.33,iron,8,3.17)
    tube(11.47,13.71,.79,3.22,brass)
    tube(11.91,13.71,.12,2.47,fire)
    box(4.28,15.97,2.16,1.64,2.25,iron,cut=.23)
    for s in [-1,1]: bolt(4.28,13.71,s*2.36,brass,.98)
    tube(18.92,7.86,2.3,3.79,brass)
    tube(29.82,7.86,20.42,3.58,oak)
    for y in [21.13,37.66,39.3]:
        tube(y,7.86,.95,3.88,brass)
    for s in [-1,1]:
        box(29.48,7.86,14.96,3.45,.28,wrap,3.34*s,.7)
        seal(29.52,7.86,s*3.65,fire,1.01)
        for a in [-1,1]:
            for i in range(3):
                y=29.52+a*(2.8+1.61*i)
                for v in [-1,1]: stroke((y,7.86),(y-a*1.05,7.86+v*1.24),.42,.16,brass if i!=1 else fire,3.6*s)
    for i in range(6):
        y=23.4+2.39*i
        panel([(y,10.92),(y+1.2,12.69),(y+2.17,10.92)],2.48,iron)
    panel([(21,5.05),(26.28,5.05),(24.1,-1),(21.3,-1.76),(20.33,-.83)],3.92,wrap)
    stroke((20.65,-.88),(24.21,.02),.81,4.09,brass)
    tube(45.98,7.86,13.46,1.58,iron)
    for y in [41.6,43.2,44.8]: tube(y,7.86,.63,1.89,brass)
    tube(51.84,7.86,5.77,2.39,black)
    tube(49.21,7.86,.79,2.56,brass)
    tube(53.99,7.86,.4,2.42,fire)
    tube(54.81,7.86,1.23,2.68,brass)
    tube(55.46,7.86,.13,1.72,black)

def mist():
    panel([(-29,10.95),(-16,11.42),(-12,10),(-10,6.75),(-16,5.68),(-26,6.56),(-29,4.6)],5.46,ice)
    panel([(-30,9.6),(-26.42,6.4),(-24.75,-.7),(-26.9,-3.28),(-30,-3)],4.95,navy)
    stroke((-26.6,-1.72),(-10.61,6.74),2.31,3.54,navy)
    stroke((-29.78,-3.1),(-29.78,10.24),1.55,5.76,black)
    stroke((-16,4.1),(-16.8,7),1.5,3.68,ice)
    for s in [-1,1]:
        box(-21.23,8.62,13.61,2.58,.24,navy,2.79*s,.87)
        box(-21.44,8.62,10.82,.53,.18,blue,2.96*s,.22)
        stroke((-24.21,-.37),(-18.66,2.6),.52,.23,blue,1.88*s)
        bolt(-27.12,2.4,s*2.54,ice,.93)
        bolt(-27.12,2.4,s*2.74,blue,.45)
    rail(-4,15,navy)
    box(3.9,11.45,8.74,1.02,4.28,black,cut=.32)
    panel([(.23,11.9),(2.5,16),(5.87,16),(7.85,11.9)],4.45,ice)
    for s in [-1,1]:
        box(4.07,13.63,3.65,2.28,.32,navy,2.29*s,.61)
        box(4.07,13.63,2.07,.6,.2,blue,2.51*s,.24)
    box(4.31,16.05,3.7,.7,4.94,navy)
    tube(29.17,7.79,24.8,3.35,black)
    rail(17.95,16,navy)
    for i in range(4):
        y=17.77+5.66*i
        panel([(y,4.68),(y+4.64,4.68),(y+6,7.92),(y+4.91,10.54),(y+.31,10.54),(y+1.32,7.87)],7.04,ice)
        for s in [-1,1]:
            stroke((y+2.68,6.43),(y+3.88,9.21),1.24,.21,navy,3.56*s)
            stroke((y+2.68,6.43),(y+3.12,7.47),.62,.17,blue,3.74*s)
    stroke((18.76,4.28),(39.7,4.28),.68,4.88,navy)
    panel([(20.5,4.1),(33.5,4.1),(32.41,3.1),(25.3,.59),(23.5,1.37)],3.39,navy)
    stroke((25.27,1.17),(31.66,3.68),.54,3.47,blue)
    tube(41.85,7.85,3.04,3.32,navy)
    tube(42.51,7.85,.77,3.37,blue)
    tube(49.63,7.85,12.92,2.49,black,10)
    tube(46.84,7.85,6.18,2.65,navy,10)
    for y in (44.71,46.65,48.59): tube(y,7.85,.59,2.8,iron,10)
    tube(54.8,7.85,.74,2.62,ice,10)
    tube(56.16,7.85,.26,1.78,iron,10)
    tube(56.31,7.85,.13,1.15,black,10)

def empty(name,parent=None):
    ob=b.data.objects.new(name,None)
    scene.collection.objects.link(ob)
    ob.parent=parent
    ob.empty_display_size=.025
    return ob

def assemble(k):
    root=empty(titles[k])
    root['variant']='ABC'[k]
    magazine=empty('Magazine',root)
    marker=empty('Muzzle',root)
    marker.location=(0,.568,.0786)
    total=0
    for (part,mat),(v,f) in batches.items():
        label=part+'_'+mat.name
        mesh=b.data.meshes.new(label)
        mesh.from_pydata([Vector(pt)*unit for pt in v],[],f)
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bmesh.ops.triangulate(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        uv=mesh.uv_layers.new()
        for face in mesh.polygons:
            axis=max(range(3), key=lambda i:abs(face.normal[i]))
            for idx in face.loop_indices:
                x,y,z=mesh.vertices[mesh.loops[idx].vertex_index].co
                uv.data[idx].uv=((y if axis!=1 else x)*7.3,(z if axis!=2 else x)*7.3)
        mesh.materials.append(mat)
        total+=len(mesh.polygons)
        ob=b.data.objects.new(label,mesh)
        scene.collection.objects.link(ob)
        ob.parent=magazine if part=='Magazine' else root
    print(titles[k], total, 'triangles')
    counts.append(total)
    return root

for k,create in enumerate([classic,ember,mist]):
    batches={}
    common(k)
    create()
    models.append(assemble(k))
    b.ops.object.select_all(action='SELECT')
    b.ops.export_scene.fbx(filepath=str(out/(titles[k]+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
    b.ops.file.pack_all()
    for area in b.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.shading.color_type='TEXTURE'
            view=area.spaces.active.region_3d
            view.view_location=Vector((0,.12,.025))
            view.view_distance=.88
            view.view_rotation=Vector((-1,-.32,-.23)).to_track_quat('-Z','Y')
    b.ops.wm.save_as_mainfile(filepath=str(out/(titles[k]+'.blend')),copy=True)
    for ob in tuple(scene.objects):
        # Release shared node names before the next independent FBX is built.
        if ob != models[-1]: ob.name=titles[k]+'_'+ob.name
        scene.collection.objects.unlink(ob)

if '--assets-only' in sys.argv:
    sys.exit(0)

for root in models:
    def link_tree(ob):
        scene.collection.objects.link(ob)
        for child in ob.children: link_tree(child)
    link_tree(root)

scene.render.engine='CYCLES'
scene.cycles.samples=5 if '--draft' in sys.argv else 16
scene.cycles.use_denoising=True
scene.cycles.max_bounces=3
scene.render.resolution_x=1600
scene.render.resolution_y=1800
scene.render.resolution_percentage=50 if '--draft' in sys.argv else 100
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.world=b.data.worlds.new('Winter twilight')
scene.world.use_nodes=True
world=scene.world.node_tree
world.nodes.get('Background').inputs[0].default_value=(.31,.4,.54,1)
scene.render.image_settings.file_format='PNG'
direction=Vector((1,.31,.24)).normalized()
rotation=(-direction).to_track_quat('-Z','Y')
def screen(x,y,z=0): return rotation @ Vector((x,y,z))
center=Vector((0,.12,.025))
b.ops.object.camera_add(location=center+direction*3)
cam=scene.camera=b.context.object
cam.rotation_euler=rotation.to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=1.125
def light(pos,power,rgb,size):
    b.ops.object.light_add(type='AREA',location=pos)
    l=b.context.object
    l.data.energy=power
    l.data.color=rgb
    l.data.shape='DISK'
    l.data.size=size
    l.rotation_euler=(center-Vector(pos)).to_track_quat('-Z','Y').to_euler()
light((1.15,-.42,1.44),48,(1,.88,.72),1.15)
light((.65,1.5,.29),26,(.61,.78,1),1.42)
light((-.64,.05,.96),65,(.63,.79,1),.93)
def ink(label,rgb):
    m=b.data.materials.new(label)
    m.use_nodes=True
    tree=m.node_tree
    e=tree.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value=(*rgb,1)
    tree.links.new(e.outputs[0],tree.nodes.get('Material Output').inputs[0])
    return m
back=ink('Slate',(.016,.024,.038))
rule=ink('Line',(.11,.14,.18))
white=ink('Paper',(.91,.94,1))
gray=ink('Text',(.45,.56,.68))
accents=[ink('Moss',(.66,.83,.38)),ink('Honey',(1.6,.54,.09)),ink('Sky',(.13,1.08,1.45))]
def plane(x,y,z,w,h,mat):
    b.ops.mesh.primitive_plane_add(size=1,location=center+screen(x,y,z))
    p=b.context.object
    p.rotation_euler=rotation.to_euler()
    p.scale=(w,h,1)
    p.data.materials.append(mat)
    p.visible_shadow=False
    p.visible_diffuse=False
    p.visible_glossy=False
plane(0,0,-1,2,2,back)
font=b.data.fonts.load('C:/Windows/Fonts/segoeuib.ttf')
mono=b.data.fonts.load('C:/Windows/Fonts/consolab.ttf')
def label(text,x,y,size,mat,face=font,align='LEFT'):
    b.ops.object.text_add(location=center+screen(x,y,.62))
    ob=b.context.object
    ob.rotation_euler=rotation.to_euler()
    ob.data.font=face
    ob.data.body=text
    ob.data.size=size
    ob.data.align_x=align
    ob.data.align_y='CENTER'
    ob.data.materials.append(mat)
    ob.visible_shadow=False
    ob.visible_diffuse=False
    ob.visible_glossy=False
for i,root in enumerate(models):
    y=(1-i)*.375
    root.location=screen(0,y-.009)
    if i: plane(0,y+.1875,.55,.914,.001,rule)
    plane(-.454,y+.155,.61,.004,.023,accents[i])
    label('ABC'[i],-.444,y+.155,.028,accents[i],mono)
    label(titles[i].upper(),-.419,y+.155,.030,white)
    label(['FIELD  /  LICHEN + IRON','FORGE  /  HEARTWOOD + GOLD','FROST  /  IVORY + WISP'][i],.455,y+.155,.017,gray,mono,'RIGHT')
scene.render.filepath=str(out/('Draft.png' if '--draft' in sys.argv else 'Lineup.png'))
b.ops.render.render(write_still=True)
if '--draft' not in sys.argv:
    # Turn only the props for the reverse three-quarter comparison.
    for i,root in enumerate(models):
        root.rotation_euler.z=math.radians(54)
        root.location=center-root.rotation_euler.to_matrix() @ center+screen(0,(1-i)*.375-.006)
    scene.render.filepath=str(out/'RearView.png')
    b.ops.render.render(write_still=True)
