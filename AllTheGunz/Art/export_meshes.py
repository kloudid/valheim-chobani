"""Bake original Blender FBX exports into flat-shaded Unity coordinates."""
from pathlib import Path
import bpy
import struct

art = Path(__file__).resolve().parent
out = art.parent / "bin" / "mesh"
out.mkdir(parents=True, exist_ok=True)
armor = ("NightguardHelmet", "NightguardChest", "NightguardLegs")
for name in ("Pistol9mmModel", "Ammo9mmModel", "Ammo556Model", "Ironwatch", "Nightguard", "NightguardPouch", *armor):
    folder = art if "9mm" in name else art / "Carbines"
    if name.startswith("Nightguard"):
        folder = art / ("RiotArmor" if name in armor else "Shields")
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
        if name in armor:
            group = obj.name
        for face in mesh.loop_triangles:
            material = mesh.materials[face.material_index].name
            # Keep only the back-of-hand guard. The character's animated
            # fingers need to close around the grips and magazines.
            if name in armor and group.endswith("Hand") and material != "Carbon":
                continue
            buf = groups.setdefault((group, material), bytearray())
            # Blender Z-up to Unity Y-up reverses handedness.
            for index in reversed(face.loops):
                x, y, z = obj.matrix_world @ mesh.vertices[mesh.loops[index].vertex_index].co
                if name in armor:
                    x, y = -x, -y  # Suit faces -Y, left arm at +X.
                u, v = mesh.uv_layers.active.data[index].uv
                buf.extend(struct.pack("<5f", x, z, y, u, v))
    if name in armor:
        arms = {side + joint for side in ("Left", "Right") for joint in ("Arm", "ForeArm", "Hand")}
        legs = {side + joint for side in ("Left", "Right") for joint in ("UpLeg", "Leg", "Foot")}
        expected = dict(NightguardHelmet={"Head"}, NightguardChest=arms | {"Spine"},
                        NightguardLegs=legs | {"Hips"})
        assert {part for part, _ in groups} == expected[name], name
        assert len(groups) <= 32 and all(0 < len(buf) <= 65535*20 for buf in groups.values())
        icon = bpy.data.images.load(str(folder / (name + ".png")), check_existing=False)
        alpha = icon.pixels[:][3::4]
        assert tuple(icon.size) == (128, 128) and min(alpha) == 0 and max(alpha) == 1
        print(name, "joint groups, runtime mesh limits and transparent icon verified")
    with (out / (name + ".bytes")).open("wb") as stream:
        stream.write(b"ATG1" + struct.pack("<i", len(groups)))
        for (group, material), data in sorted(groups.items()):
            png = (folder / (material + ".png")).read_bytes()
            key = (group + ":" if group else "") + material
            stream.write(bytes([len(key)]) + key.encode("ascii"))
            stream.write(struct.pack("<i", len(png)) + png)
            stream.write(struct.pack("<i", len(data)//20) + data)
    print(name, sum(map(len, groups.values()))//60, "triangles")
