"""Make the stylized Ironwatch ammo pickup in Blender and export its game mesh."""
import bpy as b
from math import pi, cos, sin
from pathlib import Path

out = Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version = 0
scene = b.context.scene
# Stagger three solid, faceted props to keep their silhouettes readable in a slot.
palette = ['OldGold', 'BluedIron', 'Vermilion', 'Heartwood', 'Nickel']
materials = []
for name in palette:
    mat = b.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    tex = nodes.new('ShaderNodeTexImage')
    tex.image = b.data.images.load(str(out / (name+'.png')))
    tex.interpolation = 'Closest'
    nodes.active = tex
    bs = nodes.get('Principled BSDF')
    mat.node_tree.links.new(tex.outputs[0], bs.inputs['Base Color'])
    bs.inputs['Metallic'].default_value = .7
    bs.inputs['Roughness'].default_value = .37
    materials.append(mat)

# Art grid only. Each profile transition selects the color of the next face band.
profile = [(-3.3,.61,0),(-3.21,.76,0),(-2.95,.76,1),(-2.88,.66,1),
           (-2.70,.66,0),(-2.62,.76,0),(-1.94,.76,2),(-1.55,.76,0),
           (.91,.74,0),(1.35,.49,0),(1.72,.49,1),(1.76,.40,3),
           (2.20,.40,3),(2.82,.23,4),(3.23,.065,4)]
for i,(x,y,z) in enumerate([(-1.62,.22,-.2),(0,-.13,.23),(1.62,.22,-.2)]):
    vs,fs,colors=[],[],[]
    n=8
    for h,r,_ in profile:
        for j in range(n):
            a=2*pi*(j+.5)/n
            vs.append((r*cos(a)*.01,r*sin(a)*.01,h*.01))
    for k,(_,_,color) in enumerate(profile[:-1]):
        for j in range(n):
            p=k*n+j
            q=k*n+(j+1)%n
            fs.append((p,q,q+n,p+n))
            colors.append(color)
    fs.extend([list(reversed(range(n))),list(range(len(vs)-n,len(vs)))])
    colors.extend([0,4])
    mesh=b.data.meshes.new('Round')
    mesh.from_pydata(vs,[],fs)
    for mat in materials: mesh.materials.append(mat)
    layer=mesh.uv_layers.new()
    for face,c in zip(mesh.polygons,colors):
        face.material_index=c
        for index in face.loop_indices:
            px,py,pz=mesh.vertices[mesh.loops[index].vertex_index].co
            layer.data[index].uv=((px if abs(face.normal.x)<.7 else py)*31+.5,pz*14+.5)
    obj=b.data.objects.new('Round',mesh)
    scene.collection.objects.link(obj)
    obj.location=(x*.01,y*.01,z*.01)
    obj.select_set(True)
    b.context.view_layer.objects.active=obj

# Export one mesh per material, matching the game's lightweight mesh loader.
b.ops.object.join()
b.ops.object.mode_set(mode='EDIT')
b.ops.mesh.select_all(action='SELECT')
b.ops.mesh.separate(type='MATERIAL')
b.ops.object.mode_set(mode='OBJECT')
b.ops.object.select_all(action='SELECT')
b.ops.object.origin_set(type='ORIGIN_CURSOR')
for ob in scene.objects:
    ob.name='Ammo556_'+ob.active_material.name
    assert len(ob.material_slots)==1
for area in b.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.shading.color_type='TEXTURE'
        area.spaces.active.region_3d.view_distance=.11
b.ops.export_scene.fbx(filepath=str(out/'Ammo556Model.fbx'),use_selection=True,
    axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
b.ops.file.pack_all()
b.ops.wm.save_as_mainfile(filepath=str(out/'Ammo556.blend'))
