"""Export the approved human Hà rig and face maps without editing the source."""
import bpy
import json
import sys
from pathlib import Path

game_asset = Path(__file__).resolve().parents[1]
project = Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else Path(__file__).resolve().parents[2]
if not (project/'Assets/TheHucer').is_dir():
    raise ValueError('Pass the Unity project directory after --')
out = project/'Assets/TheHucer/Resources/Finale'
out.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(game_asset/'Characters3D/FullRig/HA_HUMAN/HA_HUMAN_FullRig.blend'))
materials = []
for obj in bpy.context.scene.objects:
    if obj.type != 'MESH':
        continue
    for material in obj.data.materials:
        nodes = material.node_tree.nodes
        bsdf = next((node for node in nodes if node.type == 'BSDF_PRINCIPLED'), None)
        image = next((node.image for node in nodes if node.type == 'TEX_IMAGE' and node.image), None)
        texture = ''
        if image:
            texture = f'HaFace{len(materials)}.png'
            image.save(filepath=str(out/texture))
        rgba = bsdf.inputs['Base Color'].default_value if bsdf else material.diffuse_color
        materials.append(dict(name=material.name, color=list(rgba), texture=texture))
(out/'Human.json').write_text(json.dumps(dict(materials=materials)), encoding='utf-8')
bpy.ops.export_scene.fbx(filepath=str(out/'Human.fbx'), object_types={'ARMATURE','MESH'},
    add_leaf_bones=False, use_mesh_modifiers=False, bake_anim=False,
    axis_forward='-Z', axis_up='Y', path_mode='STRIP')
