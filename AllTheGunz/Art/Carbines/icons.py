"""Render Ironwatch inventory and small-slot previews in Blender."""
from pathlib import Path
import bpy
from mathutils import Vector

art = Path(__file__).resolve().parent
for item in ("Ironwatch", "Ammo556"):
    bpy.ops.wm.open_mainfile(filepath=str(art / (item+".blend")))
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.exposure = 1.95 if item=='Ironwatch' else .66
    style = scene.display.shading
    style.light = 'STUDIO'
    style.color_type = 'TEXTURE'
    style.show_cavity = True
    style.cavity_type = 'BOTH'
    style.show_specular_highlight = True
    style.show_object_outline = True
    style.object_outline_color = (.012,.021,.028) if item=='Ironwatch' else (.035,.024,.014)
    meshes = [o for o in scene.objects if o.type == 'MESH']
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.clip_start = .01
    direction = Vector((1,.32,.29) if item=="Ironwatch" else (.26,-1,.28)).normalized()
    cam.rotation_euler = (-direction).to_track_quat('-Z','Y').to_euler()
    cam.rotation_euler.rotate_axis('Z', -.83 if item=="Ironwatch" else .26)
    rot = cam.rotation_euler.to_quaternion()
    points = [rot.inverted() @ (o.matrix_world @ v.co) for o in meshes for v in o.data.vertices]
    low,high = [Vector([fn(p[i] for p in points) for i in range(3)]) for fn in (min,max)]
    cam.location = rot @ ((low+high)*.5) + direction*2
    cam.data.ortho_scale = max((high-low)[:2])*1.055
    for size in (128,64):
        scene.render.resolution_x = scene.render.resolution_y = size
        target = art if size==128 else art.parents[1]/'bin'
        target.mkdir(exist_ok=True)
        scene.render.filepath = str(target / (item+".png"))
        bpy.ops.render.render(write_still=True)
