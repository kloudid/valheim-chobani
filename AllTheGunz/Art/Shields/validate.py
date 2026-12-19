"""Check each editable scene and corresponding standalone FBX in background Blender."""
from pathlib import Path
import bpy as b
from mathutils import Vector

folder = Path(__file__).resolve().parent

def check(title, packed):
    scene = b.context.scene
    root = scene.objects[title]
    for marker in ("Grip", "Forearm"):
        assert scene.objects[marker].parent == root
    meshes = [o for o in scene.objects if o.type == "MESH"]
    assert all(o.parent == root and o.data.uv_layers for o in meshes)
    mats = {m for o in meshes for m in o.data.materials}
    assert "SmokeGlass" in {m.name for m in mats}
    for m in mats:
        tex = next(n for n in m.node_tree.nodes if n.type == "TEX_IMAGE")
        assert tex.image and tuple(tex.image.size) == (32, 32), m.name
        if packed:
            assert tex.image.packed_file
    pts = [o.matrix_world @ Vector(p) for o in meshes for p in o.bound_box]
    height = max(p.z for p in pts) - min(p.z for p in pts)
    assert 1.3 < height < 1.6
    tris = sum(len(o.data.loop_triangles) for o in meshes)
    print(title, "blend" if packed else "fbx", tris, round(height, 3), len(mats))
    return tris, round(height, 3), len(mats)

for title in ("Nightguard", "Kingswall", "Frostline"):
    b.ops.wm.open_mainfile(filepath=str(folder / (title + ".blend")))
    original = check(title, True)
    b.ops.wm.read_factory_settings(use_empty=True)
    b.ops.import_scene.fbx(filepath=str(folder / (title + ".fbx")), use_image_search=False)
    assert check(title, False) == original
