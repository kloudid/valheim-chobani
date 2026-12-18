"""Check the packed source scenes and independently round-trip the Unity exports."""
from pathlib import Path
import bpy as b
from mathutils import Vector

out=Path(__file__).resolve().parent
def check(name,source):
    objects=b.context.scene.objects
    assert name in objects and "Magazine" in objects and "Muzzle" in objects
    assert objects["Magazine"].parent==objects[name]
    assert objects["Muzzle"].parent==objects[name]
    meshes=[o for o in objects if o.type=='MESH']
    assert any(o.parent==objects['Magazine'] for o in meshes)
    coords=[]
    materials=set()
    count=0
    for ob in meshes:
        mesh=ob.data
        assert mesh.uv_layers and len(mesh.materials)==1 and mesh.polygons
        coords.extend(ob.matrix_world @ p.co for p in mesh.vertices)
        count+=len(mesh.loop_triangles)
        mat=ob.active_material
        materials.add(mat.name)
        assert (out/(mat.name+'.png')).is_file(), mat.name
        if source:
            tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
            assert tex.image.packed_file and tuple(tex.image.size)==(32,32)
    length=max(v.y for v in coords)-min(v.y for v in coords)
    assert .75<length<1.0 and 0<count<4000
    assert objects[name].matrix_world.translation.length<.001
    print('Checked',name,'blend' if source else 'fbx',count,len(materials),round(length,3))
    return count,materials,round(length,3)
for name in ('Ironwatch','Emberfall','Mistveil'):
    b.ops.wm.open_mainfile(filepath=str(out/(name+'.blend')))
    original=check(name,True)
    b.ops.wm.read_factory_settings(use_empty=True)
    b.ops.import_scene.fbx(filepath=str(out/(name+'.fbx')),use_image_search=False)
    assert original==check(name,False)
print('All six files passed.')
