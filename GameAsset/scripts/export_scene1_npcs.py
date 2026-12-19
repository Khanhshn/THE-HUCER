"""Copy the existing background NPC FBXs and their flat material colors to Unity."""
import bpy, json, shutil
from pathlib import Path

base = Path(__file__).resolve().parents[1]/'Characters3D/NPC_GRAYSCALE'
out = Path(__file__).resolve().parents[2]/'Assets/TheHucer/Scene01'
materials = []
for key in ('NPC_MALE', 'NPC_FEMALE'):
    source = base/key/(key+'_Grayscale_Rigged')
    bpy.ops.wm.open_mainfile(filepath=str(source.with_suffix('.blend')))
    meshes = [o for o in bpy.context.scene.objects if o.type=='MESH' and any(m.type=='ARMATURE' for m in o.modifiers)]
    assert len(meshes)==1, 'Expected one NPC mesh'
    for mat in meshes[0].data.materials:
        node = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        color = list(node.inputs['Base Color'].default_value)
        assert max(color[:3])-min(color[:3]) < .001, 'NPC must retain its grayscale design'
        materials.append({'name':key+'__'+mat.name,'color':color,'texture':'',
                          'textureScale':[1,1],'glass':False,'emission':False})
    shutil.copy2(source.with_suffix('.fbx'),out/(key+'.fbx'))
assert len({m['name'] for m in materials})==len(materials)
(out/'npc_materials.json').write_text(json.dumps({'materials':materials},indent=2),encoding='utf-8')
print('NPC_EXPORT_OK:', len(materials), 'materials, two existing FBX models; source files unchanged')
