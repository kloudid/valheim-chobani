"""Render transparent inventory sprites directly from the two FBX exports."""
from pathlib import Path
import bpy
from mathutils import Vector

art = Path(__file__).resolve().parent
for item in ("Pistol9mm", "Ammo9mm"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(art / (item+"Model.fbx")), use_image_search=False)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.resolution_x = scene.render.resolution_y = 128
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.exposure = .45
    style = scene.display.shading
    style.light = 'STUDIO'
    style.color_type = 'TEXTURE'
    style.show_cavity = True
    style.cavity_type = 'BOTH'
    style.show_specular_highlight = True
    style.show_object_outline = True
    style.object_outline_color = (.04,.022,.01)
    objects = [o for o in scene.objects if o.type == 'MESH']
    for o in objects:
        mat = o.active_material
        for node in mat.node_tree.nodes:
            if node.type == 'TEX_IMAGE':
                node.image = bpy.data.images.load(str(art / (mat.name+".png")),check_existing=True)
                node.interpolation = 'Closest'
                mat.node_tree.nodes.active = node
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    direction = Vector((1,.32,.28) if item=="Pistol9mm" else (.42,-1,.48)).normalized()
    rot = (-direction).to_track_quat('-Z','Y')
    cam.rotation_euler = rot.to_euler()
    cam.rotation_euler.rotate_axis('Z', -.25 if item=="Pistol9mm" else .22)
    rot = cam.rotation_euler.to_quaternion()
    points = [rot.inverted() @ (o.matrix_world @ Vector(p)) for o in objects for p in o.bound_box]
    low,high = [Vector([fn(p[i] for p in points) for i in range(3)]) for fn in (min,max)]
    cam.location = rot @ ((low+high)*.5) + direction
    cam.data.ortho_scale = max((high-low)[:2])*1.04
    scene.render.filepath = str(art / (item+".png"))
    bpy.ops.render.render(write_still=True)
