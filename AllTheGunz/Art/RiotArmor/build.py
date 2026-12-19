"""Blender 5.3: blender -b --factory-startup -P build.py [-- --draft].
Centimetre authoring grid, +Z up, -Y forward. Shared standing origin."""
import bpy as b, sys, random
from math import sin, cos, pi, radians
from mathutils import Vector
from pathlib import Path
out=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
scene=b.context.scene
draft='--draft' in sys.argv
rng=random.Random(556)
def material(name,hexcode,metal=.15,rough=.58,glow=0):
    rgb=bytes.fromhex(hexcode)
    im=b.data.images.new(name,32,32,alpha=False)
    pixels=[]
    for y in range(32):
        for x in range(32):
            n=rng.randint(-9,9)+rng.choice([0,0,0,0,0,14])
            if name=='Weave': n+=6*((x+y)%3==0)
            pixels.extend([max(0,min(255,v+n))/255 for v in rgb]+[1])
    im.pixels=pixels
    im.filepath_raw=str(out/(name+'.png'))
    im.file_format='PNG'
    if not draft: im.save()
    m=b.data.materials.new(name)
    m.use_nodes=True
    nt=m.node_tree
    tex=nt.nodes.new('ShaderNodeTexImage')
    tex.image=im
    tex.interpolation='Closest'
    bs=nt.nodes.get('Principled BSDF')
    nt.links.new(tex.outputs[0],bs.inputs['Base Color'])
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Roughness'].default_value=rough
    if glow:
        nt.links.new(tex.outputs[0],bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=glow
    m.diffuse_color=tuple((v/255)**2.2 for v in rgb)+(1,)
    return m
cloth=material('Weave','282c33')
pad=material('Seal','141920',.05,.64)
strap=material('Webbing','393938')
steel=material('Edge','929ca3',.82,.32)
black=material('Carbon','252b33',.5,.4)
grey=material('Pewter','414852',.54,.39)
smoke=material('Tint','183344',.64,.13)
brass=material('Patina','b87b39',.72,.34)
iron=material('Forged','494746',.66,.46)
leather=material('Hide','543228')
amber=material('Ember','fe8a29',.38,.24,.6)
white=material('Bone','c3caca',.38,.39)
blue=material('Fjord','264158',.57,.36)
ice=material('Aurora','27d2df',.3,.2,1.1)
glass=material('Polar','12718a',.65,.16)
titles=['Nightguard','Bastion','Frostline']
slots=['Helmet','Chest','Legs']
roots=[]
def emit(m,verts,faces):
    v,f,ms=batch.setdefault(joint,([],[],[]))
    base=len(v)
    v.extend([tuple(c*.01 for c in point) for point in verts])
    for face in faces:
        f.append(tuple(i+base for i in face))
        ms.append(m)
def connect(m,rings,closed=True):
    n=len(rings[0]); fs=[]
    if closed: fs.append(tuple(reversed(range(n))))
    for row in range(len(rings)-1):
        for i in range(n):
            a=row*n+i; d=row*n+(i+1)%n
            fs.append((a,d,d+n,a+n))
    if closed: fs.append(tuple(range(n*(len(rings)-1),n*len(rings))))
    emit(m,sum(rings,[]),fs)
def shell(m,x,y,levels,n=12,phase=.5):
    # Each ring: height, half-width, depth radius, optional centre offsets.
    rings=[]
    for z,w,d,*shift in levels:
        dx,dy=(shift+[0,0])[:2]
        rings.append([(x+dx+w*sin(t),y+dy-d*cos(t),z) for t in
                      (2*pi*(i+phase)/n for i in range(n))])
    connect(m,rings)
def plate(m,x,y,z,w,h,d,c=1,tip=0,side=0,lean=0):
    # Octagonal armour panel with a narrow chamfer and optional taper.
    a=w/2; u=h/2; c=min(c,a*.8,u*.8)
    poly=[(-a+c,-u),(a-c,-u),(a,-u+c),(a,u-c),(a-c,u),(-a+c,u),(-a,u-c),(-a,-u+c)]
    rings=[]
    bevel=min(.55,d*.32,a*.18,u*.18)
    for depth,inset in [(d/2,0),(-d/2+bevel,0),(-d/2,bevel)]:
        r=[]
        for X,Z in poly:
            X*=1-inset/a; Z*=1-inset/u
            X*=1+tip*Z/u
            r.append((x+X+lean*Z,y+depth+side*X,z+Z))
        rings.append(r)
    connect(m,rings)
def line(m,a,d,r=.45):
    a=Vector(a); d=Vector(d); axis=(d-a).normalized()
    v=axis.orthogonal().normalized()*r
    w=axis.cross(v)
    connect(m,[[p+v*cos(i*pi/3)+w*sin(i*pi/3) for i in range(6)] for p in (a,d)])
def visor(m,lo,hi,w,d,arc=76,sections=8,slope=0):
    # Curved shield, with thickness and a cut-away lower rim.
    rings=[]
    for i in range(sections+1):
        t=radians(arc*(2*i/sections-1))
        rings.append([((w+q)*sin(t),-(d+q)*cos(t),z) for q,z in
                      [(0,lo+slope*abs(sin(t))),(-.7,lo+slope*abs(sin(t))),(-.7,hi),(0,hi)]])
    connect(m,rings)
def finish(name):
    root=b.data.objects.new(name,None)
    scene.collection.objects.link(root)
    for key,(v,f,ms) in batch.items():
        mesh=b.data.meshes.new(key)
        mesh.from_pydata(v,[],f)
        mesh.update()
        obj=b.data.objects.new(key,mesh)
        scene.collection.objects.link(obj)
        obj.parent=root
        mats=list(dict.fromkeys(ms))
        for m in mats: mesh.materials.append(m)
        uv=mesh.uv_layers.new()
        for p,m in zip(mesh.polygons,ms):
            p.material_index=mats.index(m)
            axes=sorted(range(3),key=lambda j:abs(p.normal[j]))[:2]
            for i in p.loop_indices:
                pt=v[mesh.loops[i].vertex_index]
                uv.data[i].uv=(pt[axes[0]]*3,pt[axes[1]]*3)
    return root
def helmet():
    global joint
    joint='Head'
    shell(pad,0,0,[(159,9,10),(164,12,12),(176,12,12),(183,9,10)])
    shell(base,0,0,[(169,13,13),(176,14,15),(182,13.7,14.7),(187,11,12),(190,6,7)],14 if k==0 else 10)
    shell(trim,0,0,[(176,14.3,15.3),(177.2,14.3,15.3)],14)
    plate(black,0,11,168,21,14,5,3)
    for z in (163,166,169): plate(pad,0,14,z,19,2,1.6,.5)
    for s in [-1,1]:
        plate(base,s*11.7,0,168,5.5,15,13,2)
        line(pad,(s*12,0,175),(s*15.3,0,175),3.4)
        line(trim,(s*15,0,175),(s*15.8,0,175),2.1)
        line(steel,(s*15.8,0,175),(s*16.1,0,175),.85)
    if k==0:
        visor(smoke,160,176,15,18,85,10,1.6)
        visor(black,175,177.4,15.6,18.6,86,10)
        visor(grey,159.6,160.5,15.2,18.1,85,10,1.6)
        for x in (-9,0,9):
            y=-18.5*(1-(x/15.6)**2)**.5
            line(steel,(x,y+.4,176.2),(x,y-.5,176.2),.47)
    if k==1:
        visor(pad,165,177,15,17,80,6)
        visor(amber,171.8,174.1,16,18.5,68,6)
        visor(brass,175.6,177.5,16,19,82,6)
        plate(iron,0,-15.7,164.5,17,11.5,6,3,.19)
        for s in (-1,1):
            plate(brass,10*s,-11.2,165,7,12,5,2,.05,s*.68,s*.24)
            line(brass,(s*3,-14,178),(s*3,-9,188),1.35)
            line(brass,(s*3,-9,188),(s*3,6,190),1.35)
        for x in [-5,-2.5,0,2.5,5]: plate(pad,x,-18.85,165,1.25,6-abs(x)*.55,1,.4)
    if k==2:
        visor(glass,164,178,15,17.5,78,6,5)
        visor(ice,174.6,175.4,15.25,17.8,73,6)
        visor(white,175.7,178.7,15.6,18.5,80,6)
        plate(blue,0,-13,162.6,12,6,6,1.6)
        for s in [-1,1]:
            plate(white,9*s,-12.7,164,7,11,4,1.5,.1,.54*s,.52*s)
            plate(blue,10*s,-8,182,4,8,4,1,.05,.7*s,-.38*s)
            line(ice,(15*s,-3,171),(15*s,6,168),.66)
        for z in [161.5,163.5]: plate(pad,0,-16.2,z,7,1,1,.3)

def chest():
    global joint
    joint='Spine'
    shell(cloth,0,0,[(99,18,12),(106,19,14),(113,18,13),(131,23,15),(147,26,15),(153,21,12),(157,10,9)])
    shell(pad,0,0,[(151,13,12),(159,10,10),(163,9,9)])
    shell(base,0,0,[(151,15,13),(156 if k!=1 else 159,14,12)])
    shell(pad,0,0,[(108,20,15),(119,21,16),(138,26,17),(149,24,15),(152,18,14)])
    # Spinal carrier and articulated rear plates.
    plate(base,0,15,132,38,39,5,6,.13)
    for i in range(4):
        plate(edge,0,17.7,119+8*i,23-3*k+2*i,7,2.6,1.5,.09)
    for s in [-1,1]:
        line(trim,(s*13,18,116),(s*16,18,145),.86)
        plate(band,s*16,0,151,7,6,28,1.5)
        plate(band,s*15,-13.6,144,6,16,4,1,0,.26*s,.18*s)
        plate(trim,s*15,-16,146,5,3,1,.45)
    if k==0:
        plate(grey,0,-15.1,132,35,37,6,5,.11)
        plate(black,0,-18.4,144,28,7.5,1.9,1.4)
        plate(black,0,-18,124,14,21,2,3,.17)
        for s in [-1,1]:
            plate(grey,18*s,-11.7,125,8,27,5,2,.05,.66*s,.19*s)
            for z in (131,136):
                line(steel,(s*1,-18.5,z),(s*16,-18.5,z+2.6),.58)
            line(black,(s*8,-18.5,114),(s*13,-18.5,130),1)
            for z in (117,124,131): line(steel,(18*s,-14,z),(18*s,-15,z),.62)
    if k==1:
        for i in range(3):
            plate(iron,0,-15.5-i*.6,116+i*7,34+i*2,10,6,2,.07)
            plate(brass,0,-18.6-i*.6,113+i*7,29+i*2,1.25,1,.3)
        plate(iron,0,-17,141,43,19,8,4,.05)
        for s in (-1,1):
            line(brass,(s*2,-21,133),(s*18,-21,140),1.3)
            plate(black,s*12,-21,145,12,4,2,1)
            for i in range(3): plate(pad,s*(8+i*3),-22,145,1.3,3,1,.3)
        plate(brass,0,-21.4,142,7,14,2.4,2,-.24)
        plate(iron,0,-22.6,143,4,9,1,1)
    if k==2:
        plate(blue,0,-16,132,31,37,5,5,.12)
        for s in (-1,1):
            plate(white,s*11,-17,140,19,20,6,4,.12,.13*s,.25*s)
            line(ice,(s*2,-21,131),(s*16,-19,139),.77)
            for i in range(3):
                plate(white,s*(10+i),-15,115+i*6,14,6,6,1.5,0,.24*s,.48*s)
        plate(pad,0,-20,139,5,14,2,1)
        plate(ice,0,-21,140,1.2,7,1,.45)
    shell(band,0,0,[(107,21,17),(113,21,17)],16)
    plate(trim,0,-17,110,10,5,3,1)
    plate(pad,0,-18.5,110,6,2.5,1,.4)
    for s in [-1,1]:
        joint=('Left' if s>0 else 'Right')+'Arm'
        shell(cloth,0,0,[(118,6,7,34*s),(126,8,8,32*s),(141,9,10,29*s),(149,8,9,26*s),(152,5,7,25*s)],9)
        shell(band,32*s,0,[(124,8.5,9),(128,8.5,9)],10)
        plate(base,32*s,-5,134,12,16,10,2,.08,.3*s,-.23*s)
        if k==0:
            shell(grey,28*s,0,[(139,12,13,3*s),(146,12,13),(152,9,11,-2*s),(154,5,7,-4*s)],9)
            for z in (131,137): line(steel,(33*s,-10,z),(33*s,-11,z),.68)
        if k==1:
            for i in range(3):
                shell(brass if i==1 else iron,(33-i*2)*s,0,
                      [(135+i*6,12.8,14),(141+i*6,11.6,13,-s),(144+i*6,9,11,-2*s)],8)
            for j in (-1,0,1): line(steel,((30+j*5)*s,-12,150),((30+j*5)*s,-13.4,150),.8)
        if k==2:
            plate(white,s*31,0,145,18,17,24,4,-.18,.05,-.43*s)
            plate(blue,s*34,-12,144,10,3,1.5,.6)
            plate(ice,s*35,-13,144,5,1,1,.3)
        joint=('Left' if s>0 else 'Right')+'ForeArm'
        shell(cloth,0,0,[(92,4.8,5,40*s,-7),(98,6,6,39*s,-5),(112,7,8,36*s,-1),(121,6.6,7,34*s)],9)
        plate(edge,35*s,4,119,15,14,10,4)
        plate(base,37*s,-8,107,14 if k==1 else 12,23,7,2,.18,.21*s,-.19*s)
        for i in range(2):
            shell(band,(39-i*2)*s,-4+i*2,[(96+i*14,7+i,8+i),(99+i*14,7+i,8+i)],10)
        for j in ([-1,1] if k!=2 else [0]):
            plate(trim if k!=2 else ice,(37+j*3)*s,-11.9,107,1.25,14,1.5,.4,0,0,-.19*s)
        joint=('Left' if s>0 else 'Right')+'Hand'
        plate(pad,41*s,-7,87,10,14,11,2.4)
        plate(black,s*45,-8,88,4,8,10,1)
        for i in range(4): plate(cloth,41*s,-11+i*2.6,81,8,6,2.5,1)
        plate(pad,38*s,-12,87,5,8,5,1.6,0,0,.36*s)
def legs():
    global joint
    joint='Hips'
    shell(cloth,0,0,[(83,16,11),(91,20,13),(100,19,13),(104,18,12)])
    shell(band,0,0,[(97,21,15),(103,21,15)],14)
    plate(trim,0,-14.7,100,9,5,2,1)
    plate(base,0,-13.5,89,17 if k!=1 else 21,15,5,3,.29)
    # Finish both rear pouches on Hips before switching to limb joints.
    for s in (-1,1):
        plate(band,s*12,13,98,11,11,5,1)
        plate(edge,s*12,16,100,11,4,2,1)
    for s in (-1,1):
        joint=('Left' if s>0 else 'Right')+'UpLeg'
        shell(cloth,0,0,[(53,8,9,14*s),(61,9,10,14*s),(64,10,11,14*s),(68,9,10,14*s),(81,11,12,12*s),(91,10,12,10*s)],10)
        for i in range(2):
            shell(band,(14-i)*s,0,[(64+i*15,10+i,11+i),(68+i*15,10+i,11+i)],10)
        if k==0:
            plate(black,17*s,-8,76,15,21,7,2,.07,.33*s,-.12*s)
            for i in range(4): plate(strap,17*s,-12,69+i*4,12,2,1,.4,0,.33*s)
        elif k==1:
            for i in range(3):
                plate(iron,14*s,-10,68+8*i,20,10,7,2,.12,.15*s)
                plate(brass,14*s,-14,65+8*i,16,1.6,1,.4,0,.15*s)
            plate(leather,23*s,0,79,6,17,14,1.3)
        else:
            plate(blue,s*17,-7,75,15,22,6,2,.08,.42*s,-.2*s)
            plate(white,s*18,-10,77,11,20,5,2,.23,.42*s,-.26*s)
            plate(ice,s*17,-13,80,6,1,1,.4,0,.42*s)
        joint=('Left' if s>0 else 'Right')+'Leg'
        x=14*s
        shell(cloth,x,0,[(12,7,7),(20,8,8),(25,7,8),(37,9,10),(46,8,9),(56,8,9)],10)
        for z in (22,38,51): shell(band,x,0,[(z,9,10.6),(z+4,9,10.6)],10)
        plate(edge,x,-9,52,20 if k==1 else 18,17,9,4)
        plate(base,x,-13,52,14,12,4,3,.1)
        plate(base,x,-9,32,19 if k==1 else 15,26,7,2,.2)
        if k==0:
            for j in (-1,0,1):
                plate(grey,x+j*3.7,-12.8,33,1.5,20,1.6,.5,0,0,j*.05)
                plate(black,x+j*3.4,-15.1,52,1.4,6,1.3,.45)
        elif k==1:
            plate(brass,x,-15.2,52,10,9,2,3)
            plate(iron,x,-16.2,52,6,5,1.6,1.8)
            for j in (-1,1): line(brass,(x+j*5,-12.5,21),(x+j*8,-12.5,43),.95)
        else:
            plate(blue,x,-13,33,6,21,2,1.5,.24)
            plate(ice,x,-14,36,1.4,12,1,.4)
            plate(ice,x,-15.2,52,9,1.2,1,.5)
        joint=('Left' if s>0 else 'Right')+'Foot'
        shell(pad,x,-5,[(0,9,16),(4,9.5,16.5),(8,9,16),(13,8,10,0,4),(19,8,9,0,5)],10)
        shell(black,x,-5,[(2,9.6,17),(4,9.6,17)],10)
        plate(base,x,-14,8,16,7,14,2)
        plate(edge,x,-8,15,14,9,8,2)
        for z in (13,16): plate(band,x,-12,z,11,1.2,1,.4)

for k,title in enumerate(titles):
    base,edge,trim,band=[(grey,black,steel,strap),(iron,brass,brass,leather),(white,blue,blue,blue)][k]
    for slot,make in zip(slots,[helmet,chest,legs]):
        batch={}
        make()
        name=title+slot
        root=finish(name)
        roots.append(root)
        print(name,sum(len(p.vertices)-2 for ob in root.children for p in ob.data.polygons),'triangles')
        if not draft:
            b.ops.object.select_all(action='DESELECT')
            root.select_set(True)
            for child in root.children: child.select_set(True)
            b.context.view_layer.objects.active=root
            b.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',
                bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
            b.ops.file.pack_all()
            for area in b.context.screen.areas:
                if area.type=='VIEW_3D':
                    area.spaces.active.shading.color_type='TEXTURE'
                    view=area.spaces.active.region_3d
                    view.view_location=Vector((0,0,[1.74,1.2,.52][slots.index(slot)]))
                    view.view_distance=[.78,1.65,1.9][slots.index(slot)]
                    view.view_rotation=Vector((-.34,1,-.1)).to_track_quat('-Z','Y')
            b.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),copy=True)
        for obj in list(root.children)+[root]:
            obj.name=name+'_'+obj.name if obj!=root else name
            scene.collection.objects.unlink(obj)
for i,root in enumerate(roots):
    scene.collection.objects.link(root)
    for ob in root.children: scene.collection.objects.link(ob)
    root.location.x=(i//3-1)*1.22
    root.rotation_euler.z=radians(18)
scene.render.engine='CYCLES'
scene.cycles.samples=3 if draft else 12
scene.cycles.use_denoising=True
scene.cycles.max_bounces=3
scene.render.resolution_x=2160
scene.render.resolution_y=1480
scene.render.resolution_percentage=44 if draft else 100
scene.view_settings.look='AgX - Medium High Contrast'
scene.world=b.data.worlds.new('Dusk')
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.25,.33,.45,1)
center=Vector((0,0,1.015))
direction=Vector((0,-1,.095)).normalized()
rotation=(-direction).to_track_quat('-Z','Y')
b.ops.object.camera_add(location=center+direction*6)
cam=scene.camera=b.context.object
cam.rotation_euler=rotation.to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=3.68
def light(pos,power,rgb,size):
    b.ops.object.light_add(type='AREA',location=pos)
    l=b.context.object
    l.data.energy=power
    l.data.color=rgb
    l.data.shape='DISK'
    l.data.size=size
    l.rotation_euler=(center-Vector(pos)).to_track_quat('-Z','Y').to_euler()
light((-2,-3,3.6),410,(1,.87,.69),2.2)
light((2.2,-2.2,2.1),210,(.61,.8,1),1.6)
light((0,1.6,3.5),610,(.57,.77,1),2.4)
def ink(label,rgb):
    m=b.data.materials.new(label)
    m.use_nodes=True
    tree=m.node_tree
    e=tree.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value=(*rgb,1)
    tree.links.new(e.outputs[0],tree.nodes.get('Material Output').inputs[0])
    return m
def overlay(ob,m):
    ob.rotation_euler=rotation.to_euler()
    ob.data.materials.append(m)
    ob.visible_shadow=ob.visible_diffuse=ob.visible_glossy=False
def plane(x,y,z,w,h,m):
    b.ops.mesh.primitive_plane_add(size=1,location=center+rotation@Vector((x,y,z)))
    ob=b.context.object
    ob.scale=(w,h,1)
    overlay(ob,m)
def label(text,x,y,size,m,font='segoeuib'):
    b.ops.object.text_add(location=center+rotation@Vector((x,y,.65)))
    ob=b.context.object
    ob.data.font=b.data.fonts.load('C:/Windows/Fonts/'+font+'.ttf',check_existing=True)
    ob.data.body=text
    ob.data.size=size
    ob.data.align_x='CENTER'
    ob.data.align_y='CENTER'
    overlay(ob,m)
    return ob
paper=ink('Ivory',(1.35,1.43,1.5))
linecolor=ink('Fine',(.115,.15,.18))
accents=[ink('Moon',(.55,.75,1.2)),ink('Gold',(1.55,.61,.15)),ink('Aqua',(.12,1.15,1.45))]
plane(0,0,-2,6,5,ink('Backdrop',(.021,.03,.046)))
floor=b.data.materials.new('Floor')
floor.use_nodes=True
floor.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.025,.036,.052,1)
for i,title in enumerate(titles):
    x=(i-1)*1.22
    b.ops.mesh.primitive_cylinder_add(vertices=48,radius=.445,depth=.034,location=(x,0,-.017))
    b.context.object.data.materials.append(floor)
    b.ops.mesh.primitive_cylinder_add(vertices=48,radius=.441,depth=.006,location=(x,0,-.037))
    b.context.object.data.materials.append(accents[i])
    if i: plane(x-.61,0,-1,.002,2.23,linecolor)
    label('ABC'[i]+'    '+title.upper(),x,1.076,.124,paper)
    plane(x,.975,.7,.87,.004,accents[i])
    label(['GRAPHITE   /   SMOKED VISOR','FORGED IRON   /   BRONZE','IVORY   /   POLAR GLASS'][i],x,-1.157,.057,accents[i],'consolab')
def render(name):
    scene.render.filepath=str(out.parent.parent/'bin'/'ArmorDraft.png' if draft else out/(name+'.png'))
    b.ops.render.render(write_still=True)
render('Lineup')
if not draft:
    for root in roots: root.rotation_euler.z=radians(202)
    render('RearView')

    # Detail view keeps the three visors readable at chat size.
    for ob in scene.objects:
        if ob.type in {'MESH','FONT'}: ob.hide_render=True
    center=Vector((0,0,1.75))
    cam.location=center+direction*5
    cam.data.ortho_scale=1.45
    scene.render.resolution_y=850
    plane(0,0,-1,4,2,ink('Detail background',(.021,.03,.046)))
    for i,root in enumerate(roots[::3]):
        root.location.x=(i-1)*.48
        root.rotation_euler.z=radians(31)
        for ob in root.children: ob.hide_render=False
        label('ABC'[i]+'   '+titles[i].upper(),root.location.x,-.212,.043,accents[i])
    render('Helmets')
