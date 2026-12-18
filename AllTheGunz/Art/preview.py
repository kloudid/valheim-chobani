"""Render the saved scene in Blender's workbench."""
import bpy as b
from pathlib import Path
from mathutils import Vector
s = b.context.scene
s.render.engine='BLENDER_WORKBENCH'
style=s.display.shading
style.light='STUDIO'
style.color_type='TEXTURE'
style.show_cavity=True
style.cavity_type='BOTH'
style.show_specular_highlight=True
s.world=b.data.worlds.new('Backdrop')
s.world.color=(.028,.042,.061)
s.render.resolution_x=960
s.render.resolution_y=640
s.render.resolution_percentage=100
b.ops.object.camera_add(location=(.48,.27,.21))
cam=s.camera=b.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=.34
cam.rotation_euler=(Vector((.015,.062,.023))-cam.location).to_track_quat('-Z','Y').to_euler()
s.render.filepath=str(Path(b.data.filepath).parent/'Preview.png')
b.ops.render.render(write_still=True)
