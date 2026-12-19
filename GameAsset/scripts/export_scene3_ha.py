"""Add the in-game hair reveal to a copy of Hà v05, preserving the source rig."""
import bpy,json,shutil
from pathlib import Path
base=Path(__file__).resolve().parents[1]/'Characters3D/HA_GHOST'
out=Path(__file__).resolve().parents[2]/'Assets/TheHucer/Scene03'
out.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(base/'HA_Ghost_Rigged_DRAFT_v05.blend'))
bpy.context.scene.frame_set(1)
o=bpy.data.objects['HA_GHOST_SKINNED_MESH']
rig=bpy.data.objects['HA_GHOST_RIG']
o.shape_key_add(name='Basis')
key=o.shape_key_add(name='HairSpread')
mesh=o.data
adj={}
for f in mesh.polygons:
    if 'Hair' not in mesh.materials[f.material_index].name:continue
    for i in f.vertices:adj.setdefault(i,set()).update(f.vertices)
count=0
while adj:
    ids=set()
    stack=[next(iter(adj))]
    while stack:
        i=stack.pop()
        if i in ids:continue
        ids.add(i);stack.extend(adj.pop(i,[]))
    points=[mesh.vertices[i].co for i in ids]
    if min(v.z for v in points)>1.48:continue
    cx=sum(v.x for v in points)/len(ids)
    for i in ids:
        v=key.data[i].co
        side=1 if cx>=0 else -1
        t=max(0,min(1,(1.585-v.z)/.32))
        v.x+=side*(.39*t**.78)
        v.y+=.22*t
        v.z+=.24*t*t
        count+=1
assert count>50,count
specs=[]
for m in mesh.materials:
    n=m.node_tree.nodes
    p=next(node for node in n if node.type=='BSDF_PRINCIPLED')
    image=next((node.image for node in n if node.type=='TEX_IMAGE' and node.image),None)
    tex=''
    if image:
        filename='HA_White_Robe_Stains_v05.png' if 'Robe' in m.name else 'HA_ghost_face_'+m.name.split('_')[-1].lower()+'.png'
        shutil.copy2(base/'textures'/filename,out/filename)
        tex='Assets/TheHucer/Scene03/'+filename
    specs.append(dict(name=m.name,color=list(p.inputs['Base Color'].default_value),texture=tex,glass=False))
(out/'HaMaterials.json').write_text(json.dumps({'materials':specs},indent=2))
bpy.ops.object.select_all(action='DESELECT')
o.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'Ha.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,use_mesh_modifiers=False,bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
print('HA_OK',count,[m.name for m in mesh.materials])
