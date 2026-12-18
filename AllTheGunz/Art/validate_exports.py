"""Read-only FBX round-trip check. Run in a fresh background Blender process."""
from pathlib import Path
import bpy

art = Path(__file__).resolve().parent
expected = {"Amber", "FrostSteel", "Oxblood", "Rune", "StormIron"}
seen = set()
for model in ("Pistol9mmModel", "Ammo9mmModel"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(art / (model + ".fbx")), use_image_search=False)
    meshes = [ob for ob in bpy.context.scene.objects if ob.type == "MESH"]
    if not meshes:
        raise ValueError(f"No meshes in {model}")
    if model == "Pistol9mmModel" and not {"Slide", "Magazine"} <= {ob.name for ob in meshes}:
        raise ValueError("Missing animation nodes")
    for ob in meshes:
        if not ob.data.polygons or not ob.data.uv_layers or len(ob.material_slots) != 1:
            raise ValueError(f"Check faces, UVs and material slots on {ob.name}")
        seen.add(ob.active_material.name)
    print(f"{model}: {len(meshes)} meshes checked")
if seen != expected:
    raise ValueError(f"Unexpected or missing material names: {seen ^ expected}")
for name in sorted(seen):
    image = bpy.data.images.load(str(art / (name + ".png")), check_existing=False)
    if tuple(image.size) != (16, 16):
        raise ValueError(f"Expected a 16x16 texture for {name}")
print("All five textures decoded successfully.")

folder = art / "Carbines"
for item, model in (("Ironwatch", "Ironwatch"), ("Ammo556", "Ammo556Model")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(folder / (model + ".fbx")), use_image_search=False)
    meshes = [ob for ob in bpy.context.scene.objects if ob.type == "MESH"]
    assert meshes and all(ob.data.uv_layers and len(ob.material_slots)==1 for ob in meshes)
    if item=="Ironwatch":
        assert all(bpy.data.objects.get(node) for node in ("Magazine", "Muzzle"))
    for ob in meshes:
        tex = bpy.data.images.load(str(folder / (ob.active_material.name+".png")),check_existing=False)
        assert tuple(tex.size)==(32,32)
    icon = bpy.data.images.load(str(folder / (item+".png")),check_existing=False)
    alpha = icon.pixels[:][3::4]
    assert tuple(icon.size)==(128,128) and min(alpha)==0 and max(alpha)==1
    print(item, "FBX, textures and transparent icon verified")
