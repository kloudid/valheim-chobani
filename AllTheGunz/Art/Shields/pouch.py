"""Right-hip rig. Origin is between the pockets, local +Y faces out."""
from pathlib import Path
import bpy
from math import atan2, cos, hypot, pi, radians, sin
from mathutils import Vector

out = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0

def material(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    tree = m.node_tree
    tex = tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(out / (name + ".png")))
    tex.interpolation = 'Closest'
    tree.links.new(tex.outputs[0], tree.nodes["Principled BSDF"].inputs["Base Color"])
    return m

leather, trim, lining = map(material, ("Leather", "Bronze", "Graphite"))

def group(name, waist=False):
    node = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(node)
    node.empty_display_size = .02
    if waist:
        node.location.y = -.24
        node.rotation_euler.z = radians(65)
    return node

def box(name, pos, size, mat, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=Vector(pos)*.001)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = Vector(size)*.001
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        edge = obj.modifiers.new("Chamfer", "BEVEL")
        edge.width = bevel*.001
        edge.segments = 1
        bpy.ops.object.modifier_apply(modifier=edge.name)
    obj.data.materials.append(mat)
    obj.parent = section
    return obj

# Faceted oval with overlapping strap ends and a framed buckle at the front.
section = group("Waist", True)
for i in range(16):
    a,b = i*pi/8, (i+1)*pi/8
    x,y = 184*cos(a), 139*sin(a)
    dx,dy = 184*cos(b)-x, 139*sin(b)-y
    band = box("Strap", (x+dx/2,y+dy/2,0), (hypot(dx,dy)+4,16,58), leather)
    band.rotation_euler.z = atan2(dy,dx)
box("Buckle", (0,146,0), (74,14,66), trim, 4)
box("Inset", (0,154,0), (54,6,44), lining, 2)
box("Pin", (14,158,0), (37,5,7), trim)

# Grip above the belt, slide inside an open leather sleeve. No geometry
# across the top or the muzzle. Only visible with the pistol stowed.
section = group("Holster", True)
box("Keeper", (181,-46,-18), (22,78,110), leather, 4)
for x in (189,251):
    box("Sleeve", (x,-48,-72), (10,107,132), leather, 4)
box("Front seam", (220,1,-72), (64,9,130), lining, 2)
box("Rear seam", (220,-97,-89), (64,9,96), lining, 2)
box("Binding", (257,-48,-29), (6,110,19), lining, 2)
box("Snap", (262,-48,-29), (6,14,14), trim, 2)

# Millimetres. Each slot fits the 40 x 59 mm magazine base at z=0.
section = group("Pockets")
box("Belt pad", (0,-52,0), (183,26,107), leather, 6)
box("Belt", (0,-67,0), (205,22,55), lining, 4)
for x in (-40,40):
    box("Loop", (x,-71,0), (32,28,78), leather, 3)
    box("Floor", (x,0,-14), (73,88,14), lining, 3)
    for sign in (-1,1):
        box("Side", (x+sign*31,0,5), (10,80,48), leather)
    box("Pocket", (x,40,-1), (73,12,44), leather, 3)
    box("Lip", (x,46,14), (72,6,9), trim, 1)
    box("Tab", (x,47,-5), (21,7,26), lining, 3)
    box("Stud", (x,52,-4), (10,5,10), trim, 2)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'NightguardPouch.fbx'), axis_forward='-Z',
    axis_up='Y', bake_anim=False, path_mode='STRIP', add_leaf_bones=False)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'NightguardPouch.blend'))
