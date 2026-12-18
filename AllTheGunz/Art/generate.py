"""Run with Blender in background mode. All dimensions are artistic game units."""
import bpy as b, math, random
from pathlib import Path
from mathutils import Vector
out = Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
random.seed(13)
parts = []
def material(name, color, metal, glow=False):
    m = b.data.materials.new(name)
    m.use_nodes = True
    tree = m.node_tree
    shader = tree.nodes.get("Principled BSDF")
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = .38
    img = b.data.images.new(name, width=16, height=16, alpha=False)
    pixels = []
    for y in range(16):
        streak = random.uniform(.76,1.12)
        for x in range(16):
            value = streak * random.choice([.78,.95,1,1,1.18])
            pixels.extend([min(1,c*value) for c in color]+[1])
    img.pixels[:] = pixels
    img.filepath_raw = str(out/(name+".png"))
    img.file_format = 'PNG'
    img.save()
    tex = tree.nodes.new('ShaderNodeTexImage')
    tex.image, tex.interpolation = img, 'Closest'
    tree.links.new(tex.outputs[0],shader.inputs["Base Color"])
    if glow:
        shader.inputs["Emission Color"].default_value = (*color,1)
        shader.inputs["Emission Strength"].default_value = 2
    return m

iron = material("StormIron",(.23,.31,.4),.8)
edge = material("FrostSteel",(.52,.65,.73),.8)
hide = material("Oxblood",(.54,.24,.14),.08)
gold = material("Amber",(.93,.61,.25),.68)
rune = material("Rune",(.08,.91,1),.1,True)

def shape(name, pos, size, mat, tilt=0, sides=0, bevel=0):
    if sides:
        b.ops.mesh.primitive_cylinder_add(vertices=sides, radius=.5, depth=1)
    else:
        b.ops.mesh.primitive_cube_add(size=1)
    ob = b.context.object
    ob.name, ob.location, ob.dimensions = name, Vector(pos)*.01, Vector(size)*.01
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.rotation_euler.x = math.radians(tilt)
    if bevel:
        mod = ob.modifiers.new("Facets","BEVEL")
        mod.width, mod.segments = bevel*.01, 1
        b.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    parts.append(ob)
    return ob

def export(name):
    b.ops.object.select_all(action='DESELECT')
    for ob in parts:
        ob.select_set(True)
    print(name, sum(len(p.vertices)-2 for ob in parts for p in ob.data.polygons), "triangles")
    b.ops.export_scene.fbx(filepath=str(out/(name+".fbx")),use_selection=True,
        axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
    parts.clear()

shape("Grip",(0,-.15,-.35),(3.4,5.2,10),iron,-14,bevel=.6)
for i in range(6):
    shape("Wrap",(0,-.96+i*.34,-3.6+i*1.33),(3.62,5.36,1.19),hide,-14,bevel=.23)
shape("Magazine",(0,-1.34,-5.05),(3.95,5.9,1.3),gold,-14,bevel=.25)
shape("Frame",(0,6,4.7),(4.1,18.5,2.6),iron,bevel=.42)
slide = shape("Slide",(0,7,7.25),(4.4,21,3.9),edge,bevel=.72)
ornaments = [shape("Crown",(0,16.4,7.25),(4.7,2,4.25),gold,bevel=.65),
    shape("Sight",(0,15.8,9.6),(.75,1.2,.85),rune)]
for x in (-2.21,2.21):
    ornaments.append(shape("Inlay",(x,6.1,7.25),(.12,17.5,1.72),iron))
    for y in (-1.5,0,1.5):
        ornaments.append(shape("Stripe",(x*1.04,y,7.25),(.14,.52,2),gold,-20))
    for y,t in ((8,38),(9,-38),(10,38)):
        ornaments.append(shape("Glyph",(x*1.04,y,7.25),(.17,.36,1.5),rune,t))
for ob in ornaments:
    ob.parent = slide
    ob.matrix_parent_inverse = slide.matrix_world.inverted()
shape("Guard",(0,5,-.35),(1.25,6,.85),gold,bevel=.15)
shape("Arch",(0,8,1.65),(1.25,.95,4.7),gold,-10,bevel=.15)
shape("Accent",(0,4.6,2),(1,.87,2.9),edge,16)
export("Pistol9mmModel")
for i in range(3):
    x = (i-1)*1.55
    shape("Round",(x,0,0),(1.4,1.4,3.2),gold,sides=8,bevel=.12)
    shape("Band",(x,0,-1.35),(1.47,1.47,.35),iron,sides=8)
    shape("Tip",(x,0,1.92),(1.31,1.31,1.28),edge,sides=8,bevel=.42)
    shape("Gleam",(x,0,.95),(1.43,1.43,.21),rune,sides=8)
export("Ammo9mmModel")
for ob in b.context.scene.objects:
    if ob.select_get():
        ob.location = Vector((.05+(ob.location.x*.38), .15+ob.location.x*1.35, ob.location.z-.025))
b.ops.file.pack_all()
b.ops.wm.save_as_mainfile(filepath=str(out/"AllTheGunz.blend"))
