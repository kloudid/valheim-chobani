"""Run headless with Blender. Verify all nine standalone scenes and round-trip FBX files."""
import bpy as b
from pathlib import Path
out=Path(__file__).resolve().parent
def stats(slot,packed):
    obs=list(b.context.scene.objects)
    assert all(o.type in ('MESH','EMPTY') for o in obs)
    assert len([o for o in obs if o.type=='EMPTY'])==1
    mesh=[o for o in obs if o.type=='MESH']
    assert len(mesh)==dict(Helmet=1,Chest=7,Legs=7)[slot], [o.name for o in mesh]
    for ob in mesh:
        if title == 'Nightguard' and slot == 'Legs' and ob.name.endswith('Foot'):
            assert max((ob.matrix_world @ v.co).z for v in ob.data.vertices) < .25, ob.name
        if title == 'Nightguard' and slot == 'Legs' and ob.name == 'Hips':
            rear = [ob.matrix_world @ v.co for v in ob.data.vertices]
            for side in (-1, 1):
                assert any(p.y > .159 and side*p.x > .065 and p.z > .97 for p in rear), 'Missing rear pouch'
        assert ob.data.uv_layers and ob.data.materials
        assert not ob.data.validate()
        for m in ob.data.materials:
            imgs=[n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE']
            assert imgs and all(im and im.size[0]==32 and (not packed or im.packed_file) for im in imgs),m.name
    z=[(o.matrix_world@v.co).z for o in mesh for v in o.data.vertices]
    return sum(len(p.vertices)-2 for o in mesh for p in o.data.polygons),round(min(z),3),round(max(z),3)
for title in ('Nightguard','Bastion','Frostline'):
    for slot in ('Helmet','Chest','Legs'):
        base=out/(title+slot)
        b.ops.wm.open_mainfile(filepath=str(base.with_suffix('.blend')))
        source=stats(slot,True)
        b.ops.wm.read_factory_settings(use_empty=True)
        b.ops.import_scene.fbx(filepath=str(base.with_suffix('.fbx')),use_image_search=False)
        exported=stats(slot,False)
        assert source==exported,(source,exported)
        print('PASS',title,slot,source)
