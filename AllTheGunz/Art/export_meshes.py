"""Bake original Blender FBX exports into flat-shaded Unity coordinates."""
from pathlib import Path
import bpy
import struct

art = Path(__file__).resolve().parent
out = art.parent / "bin" / "mesh"
out.mkdir(parents=True, exist_ok=True)
for name in ("Pistol9mmModel", "Ammo9mmModel", "Ammo556Model", "Ironwatch", "Nightguard", "NightguardPouch"):
    folder = art if "9mm" in name else art / "Carbines"
    if name.startswith("Nightguard"):
        folder = art / "Shields"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(folder / (name + ".fbx")), use_image_search=False)
    groups = {}
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        # Preserve moving parts, including the decorative children of the slide.
        part = obj
        anchors = ("Waist", "Pockets", "Holster") if name == "NightguardPouch" else ("Magazine", "Slide")
        while part.parent and part.name not in anchors:
            part = part.parent
        group = part.name if part.name in anchors else ""
        buf = groups.setdefault((group, obj.active_material.name), bytearray())
        for face in mesh.loop_triangles:
            # Blender Z-up to Unity Y-up reverses handedness.
            for index in reversed(face.loops):
                x, y, z = obj.matrix_world @ mesh.vertices[mesh.loops[index].vertex_index].co
                u, v = mesh.uv_layers.active.data[index].uv
                buf.extend(struct.pack("<5f", x, z, y, u, v))
    with (out / (name + ".bytes")).open("wb") as stream:
        stream.write(b"ATG1" + struct.pack("<i", len(groups)))
        for (group, material), data in sorted(groups.items()):
            png = (folder / (material + ".png")).read_bytes()
            key = (group + ":" if group else "") + material
            stream.write(bytes([len(key)]) + key.encode("ascii"))
            stream.write(struct.pack("<i", len(png)) + png)
            stream.write(struct.pack("<i", len(data)//20) + data)
    print(name, sum(map(len, groups.values()))//60, "triangles")
