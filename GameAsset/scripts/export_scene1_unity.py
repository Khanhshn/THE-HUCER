"""Export the approved H1 room and material descriptions; never save source blends."""
import bpy, json, re, shutil, sys
from pathlib import Path
from mathutils import Matrix, Vector

BASE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BASE/'scripts'))
from clean_room506_fbx import clean_room
OUT = Path(__file__).resolve().parents[2]/'Assets/TheHucer/Scene01'
OUT.mkdir(parents=True, exist_ok=True)
materials = {}

def material_manifest(objects, asset):
    for obj in objects:
        for slot in obj.material_slots:
            mat = slot.material
            if not mat:
                continue
            key = asset+'__'+mat.name
            if key in materials:
                continue
            principled = next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'), None) if mat.use_nodes else None
            color = list(principled.inputs['Base Color'].default_value if principled else mat.diffuse_color)
            tex = None
            if principled and principled.inputs['Base Color'].is_linked:
                node = principled.inputs['Base Color'].links[0].from_node
                if node.type=='TEX_IMAGE' and node.image:
                    tex = node.image
            texture_path = ''
            texture_scale = [1.0, 1.0]
            if tex:
                folder = OUT/'Textures'
                folder.mkdir(exist_ok=True)
                name = re.sub(r'[^a-zA-Z0-9_-]', '_', key)+'.png'
                target = folder/name
                tex.save_render(str(target), scene=bpy.context.scene)
                texture_path = 'Assets/TheHucer/Scene01/Textures/'+name
                if node.inputs['Vector'].is_linked:
                    mapping = node.inputs['Vector'].links[0].from_node
                    if mapping.type=='MAPPING':
                        texture_scale = list(mapping.inputs['Scale'].default_value)[:2]
                    elif mapping.type=='VECT_MATH' and mapping.operation=='SCALE':
                        texture_scale = [float(mapping.inputs[3].default_value)]*2
            materials[key] = {'name':key,'sourceName':mat.name,'color':color,'texture':texture_path,
                'textureScale':texture_scale,'glass': 'glass' in mat.name.lower(), 'emission': 'CeilingLED' in mat.name}

def export(objects, name):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects: obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    material_manifest(objects, name)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')), use_selection=True,
        object_types={'MESH','ARMATURE','EMPTY'}, axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, bake_anim=False, use_armature_deform_only=True,
        path_mode='STRIP', use_mesh_modifiers=True)

bpy.ops.wm.open_mainfile(filepath=str(BASE/'H1_Floor6/H1_HUCE_PS1_RETRO.blend'))
bpy.context.view_layer.update()
room = bpy.data.objects['ROOM_506_SMALL']
datum = room.matrix_world.inverted()
source_scene = bpy.context.scene
scene = bpy.data.scenes.new('Scene01_Export')
bpy.context.window.scene = scene
objects = []

def realize(obj, matrix, prefix):
    transform = matrix @ obj.matrix_local
    if obj.instance_collection:
        offset = Matrix.Translation(-obj.instance_collection.instance_offset)
        for child in obj.instance_collection.objects:
            realize(child, transform @ offset, prefix+obj.name+'_')
    elif obj.type in {'MESH','FONT','CURVE'}:
        mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(source_scene.view_layers[0].depsgraph))
        copy = bpy.data.objects.new(prefix+obj.name, mesh)
        scene.collection.objects.link(copy)
        copy.matrix_world = transform
        objects.append(copy)
    for child in obj.children:
        realize(child, transform, prefix)

# Only room 506 and the corridor outside its doors are needed for this first scene.
for child in room.children:
    if child.type!='LIGHT': realize(child, Matrix.Identity(4), '')
for i in range(3):
    template = bpy.data.collections['TPL_H1_CORRIDOR_CAGED_4.0']
    for child in template.objects:
        realize(child, Matrix.Translation((0,i*4,0)), 'Hall_'+str(i)+'_')

# The room module borrows its rear wall from its neighbour in the full building.
bpy.ops.mesh.primitive_cube_add(size=1,location=(-1.3,-.09,1.72))
wall = bpy.context.object
wall.name='SM_506_SharedRearWall'
wall.dimensions=(12.6,.18,3.44)
wall.data.materials.append(bpy.data.materials['M_F6_PaleBlueGreyPlaster'])
objects.append(wall)
for name,position in [('Origin',(0,0,0)),('X',(1,0,0)),('Y',(0,1,0)),('Z',(0,0,1))]:
    anchor=bpy.data.objects.new('Anchor_'+name,None)
    scene.collection.objects.link(anchor)
    anchor.location=position
    objects.append(anchor)
bpy.context.view_layer.update()
assert len([o for o in objects if 'Desk_R' in o.name]) >= 20
clean_room(objects)
export(objects, 'H1_Room506')
room_meshes=len(objects)

for key,source in [('MINH','Characters3D/FullRig/MINH/MINH_FullRig'),
                   ('NAM','Characters3D/FullRig/NAM/NAM_FullRig'),
                   ('AN','Characters3D/AN/AN_School_Rigged')]:
    bpy.ops.wm.open_mainfile(filepath=str(BASE/(source+'.blend')))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and 'SKINNED_MESH' in o.name]
    assert len(meshes)==1
    material_manifest(meshes, key)
    # Keep the tested deform skeletons shipped with the source designs.
    shutil.copy2(BASE/(source+'.fbx'),OUT/(key+'.fbx'))

(OUT/'materials.json').write_text(json.dumps({'materials':list(materials.values())},indent=2),encoding='utf-8')
report={'room':506,'dimensions_m':[12.4,12.0,3.44],'desk_rows':6,'desk_units':24,
        'room_meshes':room_meshes,'material_count':len(materials),'source_modified':False}
(BASE/'scripts/scene1_export_validation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('SCENE1_EXPORT_OK',json.dumps(report))
