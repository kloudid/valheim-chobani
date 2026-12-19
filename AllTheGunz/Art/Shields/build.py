"""Generate three original AllTheGunz shield models and comparison renders."""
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

titles=['Nightguard','Kingswall','Frostline']
models=[]
counts=[]
unit=.01
rubber=finish('Rubber',(23,26,31),.1,.68)
black=finish('Graphite',(48,52,59),.32,.46)
iron=finish('Iron',(67,78,90),.65,.38)
steel=finish('Steel',(141,156,167),.74,.3)
bronze=finish('Bronze',(187,111,46),.66,.36)
gold=finish('Brass',(239,178,78),.67,.31)
wood=finish('Timber',(122,54,29),.03,.62,wood=True)
hide=finish('Leather',(72,32,17),.05,.66,wood=True)
red=finish('Oxblood',(153,36,23),.14,.56)
ice=finish('Porcelain',(204,218,217),.32,.34)
navy=finish('Nightsteel',(34,51,70),.54,.38)
glow=finish('Glacier',(24,222,255),.18,.25,2.6)
glass=finish('SmokeGlass',(106,174,192),.25,.18)
bs=glass.node_tree.nodes.get('Principled BSDF')
bs.inputs['Transmission Weight'].default_value=.38
bs.inputs['IOR'].default_value=1.46

# Centimetre grid. Front faces -Y. Angled side plates fold back toward the wielder.
def plate(poly,y,d,m,bend=0):
    vs,fs=batches.setdefault(m,([],[]))
    n=len(poly)
    start=len(vs)
    for h in [y-d/2,y+d/2]:
        vs.extend((x,h+bend*(abs(x)-23),z) for x,z in poly)
    fs.extend([list(range(start,start+n)),list(range(start+n,start+2*n))])
    for i in range(n):
        a=start+i
        c=start+(i+1)%n
        fs.append([a,c,c+n,a+n])

def rect(x,z,w,h,y,d,m,r=0,bend=0):
    a,b=x-w/2,x+w/2
    l,u=z-h/2,z+h/2
    points=[(a,l),(b,l),(b,u),(a,u)] if not r else [
        (a+r,l),(b-r,l),(b,l+r),(b,u-r),(b-r,u),(a+r,u),(a,u-r),(a,l+r)]
    plate(points,y,d,m,bend)

def stud(x,z,r,y,m,n=6,d=.65):
    plate([(x+r*cos(i*2*pi/n),z+r*sin(i*2*pi/n)) for i in range(n)],y,d,m)

def pair(poly,y,d,m,bend=0):
    for s in [-1,1]:
        plate([(x*s,z) for x,z in poly],y,d,m,bend)

def frame(w,h,t,y,d,m):
    for s in [-1,1]:
        rect(0,43+s*(h+t)/2,w+2*t,t,y,d,m)
        rect(s*(w+t)/2,43,t,h,y,d,m)

def core(w,h,m,top=69,bottom=-69):
    # Open shell around a separate, tinted window.
    l,u=43-h/2,43+h/2
    rect(0,(top+u)/2,46,top-u,0,3,m)
    rect(0,(bottom+l)/2,46,l-bottom,0,3,m)
    for s in [-1,1]:
        rect(s*(23+w/2)/2,43,23-w/2,h,0,3,m)
    rect(0,43,w,h,0,.72,glass)
    frame(w,h,1.3,1.9,1.2,rubber)
    frame(w,h,2.7,-2.3,2.6,rubber)
    frame(w,h,1,-3.7,.38,steel if k==0 else gold if k==1 else glow)
    for s in [-1,1]:
        for t in [-1,1]:
            stud(s*(w/2+1.8),43+t*(h/2+1.7),.47,-3.68,steel)

def night():
    core(27,9,black)
    wing=[(23,69),(30,68.8),(34,67.5),(37,64),(38,59),(38,-30),(31,-69),(23,-69)]
    pair(wing,0,3,black,.36)
    pair([(37,63),(38.35,59),(38.35,-30),(31.35,-69),(30,-69),(36.9,-30)],0,3.45,rubber,.36)
    rect(0,-67,46,4,0,3.36,rubber)
    pair([(23,-65),(31.8,-65),(31,-69),(23,-69)],0,3.36,rubber,.36)
    frame(29,11,1.55,-3.64,.55,black)
    rect(0,49.9,33,1.2,-4.1,1.8,iron,.35)
    for s in [-1,1]:
        for z in (20,16,-9,-13,-37,-41):
            x=30 if z>-30 else 29
            stud(s*x,z,1.03,-1.68+.36*(x-23),rubber)
            stud(s*x,z,.64,-2.04+.36*(x-23),steel)
    # Subdued rank marking stamped into the black finish.
    for z in [-48,-53]:
        plate([(-7,z+3),(0,z),(7,z+3),(7,z+.6),(0,z-2.4),(-7,z+.6)],-1.59,.22,iron)

def king():
    core(28,10,hide,67,-64)
    pair([(23,67),(39,61),(39,-38),(33,-56),(23,-64)],0,3,iron,.23)
    plate([(-23,-63),(23,-63),(0,-77)],0,3,iron)
    for i in range(-3,4):
        x=i*6.45
        rect(x,-13,6.28,100,-1.85,1,wood if i%2 else red,.4)
        rect(x,58,6.28,17,-1.85,1,wood,.4)
    for x in [-19.5,19.5]: rect(x,43,6,13,-1.85,1,wood,.35)
    pair([(23,66),(37,60),(37,-37),(31,-55),(23,-61)],-1.85,1,wood,.23)
    pair([(34,63),(39.5,61),(39.5,-38),(33,-56),(23,-64),(23,-58),(29,-52),(34,-37)],0,6,bronze,.23)
    pair([(0,74),(23,67),(23,61),(0,67)],0,6,bronze)
    pair([(23,67),(39,61),(39,55),(23,61)],0,6.18,bronze,.23)
    plate([(-23,-58),(0,-70),(23,-58),(23,-64),(0,-77),(-23,-64)],0,6,bronze)
    for z in [30,-39]:
        rect(0,z,46,5,-2.6,1.6,iron)
        pair([(23,z-2.5),(35,z-2.5),(35,z+2.5),(23,z+2.5)],-2.6,1.6,iron,.23)
        for x in [-20,-10,0,10,20]: stud(x,z,.9,-3.6,gold)
    for s in [-1,1]:
        for z in [-36,-19,0,19,38,56]:
            stud(s*36.6,z,1.08,-.07,gold,8)
    # Winged bronze boss with a forged diamond inlay.
    for i in range(3):
        pair([(10,9-i*6),(22,14-i*6),(19,9-i*6),(10,5-i*6)],-2.8,1.05,gold)
    for r,y,d,m in [(15,-3.3,2,bronze),(13,-4.6,1.3,gold),(11.6,-5.5,1.7,iron),(8,-6.7,1.4,black)]:
        stud(0,0,r,y,m,12,d)
    stud(0,0,6,-7.6,gold,4)
    stud(0,0,3.5,-8,red,4)
    plate([(0,-34),(-5,-15),(0,-17),(5,-15)],-2.75,.8,bronze)
    frame(30,12,2,-3.75,.8,bronze)

def frost():
    core(36,8,navy,68,-67)
    pair([(23,68),(38,53),(38,13),(34,9),(34,-14),(39,-20),(39,-53),(26,-67),(23,-67)],0,3.4,navy,.38)
    rect(0,59,45.9,16,-2.15,1.8,ice,2)
    rect(0,66,17,6,-2.8,2,navy,1)
    rect(0,65,10,1.4,-4,.6,glow)
    for s in [-1,1]:
        rect(s*13,43,1.1,8,-1,1,navy)
        for i in range(3): rect(s*(10+i*3.5),57,2,4,-3.2,.5,iron,.45)
    pair([(23,66),(36,53),(36,16),(31,10),(23,16)],-2.25,1.65,ice,.38)
    pair([(23,10),(32,4),(32,-12),(23,-20)],-2,1.5,iron,.38)
    pair([(23,-24),(37,-18),(37,-51),(26,-63),(23,-63)],-2.25,1.65,ice,.38)
    pair([(1,35),(23,35),(23,16),(8,0),(1,7)],-2.25,1.65,ice)
    pair([(1,-21),(23,-9),(23,-63),(10,-63),(1,-49)],-2.25,1.65,ice)
    pair([(10,-33),(18,-29),(18,-55),(13,-55),(10,-50)],-3.25,.55,navy)
    for s in [-1,1]:
        rect(14*s,-40,1.8,13,-3.65,.55,glow,.62)
        for z in [-26,23,30]: stud(19*s,z,.89,-3.3,iron)
    for r,y,m in [(15,-3.35,iron),(13,-3.85,navy),(8,-4.35,glow),(5,-4.85,navy)]:
        stud(0,-6,r,y,m,4,.75)
    pair([(0,-62),(6,-62),(10,-68),(0,-68)],-1.6,3,rubber)
    for i in range(3): rect(0,-51-i*3,6+i*2,1,-2,.7,steel)

def harness():
    trim=[iron,bronze,steel][k]
    lining=hide if k==1 else rubber
    for z in [-21,13]:
        rect(0,z,46,5,2.2,2,trim,.8)
        for x in [-20,-13,13,20]: stud(x,z,.94,3.5,steel,6,1)
    rect(-9,-4,18,35,4,3.1,lining,2)
    for z in range(-18,12,5): rect(-9,z,16,4.5,5.9,1.65,lining,.8)
    for z in [-15,7]: rect(11,z,5,4,8.5,15,trim,.8)
    rect(11,-4,3.7,20,14,4,lining,1)
    for z in range(-12,6,3): rect(11,z,4,1,14,4.4,trim if k==1 else black)
    for z in [-17,9]: rect(-9,z,6,2.4,10,16,lining,.4)
    rect(-9,-4,6,27,17.5,2.4,lining,1)
    rect(-9,1,7,5,19,1.3,trim,.6)
    rect(-9,1,5,2.5,19.8,.6,lining)
    for name,x,y in [('Grip',11,14),('Forearm',-9,11)]:
        marker=empty(name,root)
        marker.location=(x*.01,y*.01,-.04)

def empty(name,parent=None):
    ob=b.data.objects.new(name,None)
    scene.collection.objects.link(ob)
    ob.parent=parent
    ob.empty_display_size=.025
    return ob

for k,create in enumerate([night,king,frost]):
    root=empty(titles[k])
    root["variant"]="ABC"[k]
    batches={}
    create()
    harness()
    total=0
    for mat,(v,f) in batches.items():
        label=mat.name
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
                uv.data[idx].uv=((y if axis!=1 else x)*2.25,(z if axis!=2 else x)*2.25)
        mesh.materials.append(mat)
        total+=len(mesh.polygons)
        ob=b.data.objects.new(label,mesh)
        scene.collection.objects.link(ob)
        ob.parent=root
    print(titles[k], total, 'triangles')
    counts.append(total)
    models.append(root)
    b.ops.object.select_all(action='SELECT')
    b.ops.export_scene.fbx(filepath=str(out/(titles[k]+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
    b.ops.file.pack_all()
    for area in b.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.shading.color_type='TEXTURE'
            view=area.spaces.active.region_3d
            view.view_location=Vector((0,0,0))
            view.view_distance=2.15
            view.view_rotation=Vector((-.27,1,-.12)).to_track_quat('-Z','Y')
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
scene.render.resolution_x=1920
scene.render.resolution_y=1280
scene.render.resolution_percentage=50 if '--draft' in sys.argv else 100
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.world=b.data.worlds.new('Winter twilight')
scene.world.use_nodes=True
world=scene.world.node_tree
world.nodes.get('Background').inputs[0].default_value=(.31,.4,.54,1)
scene.render.image_settings.file_format='PNG'
direction=Vector((.29,-1,.12)).normalized()
rotation=(-direction).to_track_quat('-Z','Y')
def screen(x,y,z=0): return rotation @ Vector((x,y,z))
center=Vector((0,0,0))
b.ops.object.camera_add(location=center+direction*3)
cam=scene.camera=b.context.object
cam.rotation_euler=rotation.to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=3.24
def light(pos,power,rgb,size):
    b.ops.object.light_add(type='AREA',location=pos)
    l=b.context.object
    l.data.energy=power
    l.data.color=rgb
    l.data.shape='DISK'
    l.data.size=size
    l.rotation_euler=(center-Vector(pos)).to_track_quat('-Z','Y').to_euler()
light((-1.65,-2.6,2.7),310,(1,.88,.72),1.15)
light((2.1,-1.4,.65),115,(.61,.78,1),1.42)
light((-.64,1.3,1.96),280,(.63,.79,1),.93)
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
accents=[ink('Moss',(.52,.74,.95)),ink('Honey',(1.6,.54,.09)),ink('Sky',(.13,1.08,1.45))]
def plane(x,y,z,w,h,mat):
    b.ops.mesh.primitive_plane_add(size=1,location=center+screen(x,y,z))
    p=b.context.object
    p.rotation_euler=rotation.to_euler()
    p.scale=(w,h,1)
    p.data.materials.append(mat)
    p.visible_shadow=False
    p.visible_diffuse=False
    p.visible_glossy=False
plane(0,0,-1,5,4,back)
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
    x=(i-1)*1.07
    root.location=screen(x,-.01)
    accent=accents[i]
    if i: plane(x-.535,0,.55,.002,1.94,rule)
    label("ABC"[i],x-.415,.925,.099,accent,mono)
    label(titles[i].upper(),x-.314,.925,.105,white)
    plane(x,.825,.55,.83,.003,accent)
    label(['GRAPHITE    /    SMOKED GLASS','TIMBER    /    BRONZE','FROST STEEL    /    GLACIER'][i],x,-.875,.058,gray,mono,'CENTER')
    label(str(counts[i])+' TRIS',x,-.968,.049,accent,mono,'CENTER')
for rear in (False,True):
    if rear:
        for root in models: root.rotation_euler.z=math.radians(225)
    scene.render.filepath=str(out/('RearView.png' if rear else 'Lineup.png'))
    b.ops.render.render(write_still=True)
