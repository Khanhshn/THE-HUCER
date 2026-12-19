"""Export H1 for the night chapter without saving or changing the source blend."""
import bpy, bmesh, json, re, math, hashlib, sys
from pathlib import Path
from mathutils import Matrix, Vector

BASE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BASE/'scripts'))
from h1_surfaces import clean_surfaces, join_landing_trim
OUT = Path(__file__).resolve().parents[2]/'Assets/TheHucer/Scene02'
if '--output-dir' in sys.argv:
    OUT = Path(sys.argv[sys.argv.index('--output-dir') + 1])
quest = '--scene06' in sys.argv
if quest and '--output-dir' not in sys.argv: OUT=OUT.parent/'Scene06'
OUT.mkdir(parents=True, exist_ok=True)
SOURCE = BASE/'H1_Floor6/H1_HUCE_PS1_RETRO.blend'
source_hash = hashlib.sha256(SOURCE.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))

assert bpy.context.scene.get('H1_staff_rooms_six_metre_revision'), 'Update the saved H1 staff-room asset first.'
for name in ['CTRL_SEC_INDEPENDENT_GATE_LEFT_STAIR', 'CTRL_SEC_INDEPENDENT_GATE_RIGHT']:
    bpy.data.objects[name]['do_mo'] = 0
if quest:
    # The leaf instances of the three keyed rooms are exported separately.
    for ob in bpy.context.scene.objects:
        match=re.fullmatch(r'HINGE_([2-6]\d\d)_(FRONT|REAR)_([LR])',ob.name)
        if match and int(match[1]) not in (404,207,603,506):
            ob.rotation_euler.z=math.radians(87 if match[3]=='L' else -87)
        if re.fullmatch(r'HINGE_H1_Staff_F[345]_[LR]',ob.name):
            ob.rotation_euler.z+=math.radians(88 if ob.name.endswith('_L') else -88)
bpy.context.scene.frame_set(1)
bpy.context.view_layer.update()
source = bpy.context.scene
datum = bpy.data.objects['ROOM_506_SMALL'].matrix_world.inverted()
deps = bpy.context.evaluated_depsgraph_get()
export_scene = bpy.data.scenes.new('Scene02_Export')
bpy.context.window.scene = export_scene
batches, material_specs, diagnostics = {}, {}, []
moving = {}

def register(mat):
    if mat.name in material_specs: return
    p = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if mat.use_nodes else None
    color = list(p.inputs['Base Color'].default_value if p else mat.diffuse_color)
    tex = next((n for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None) if mat.use_nodes else None
    target = ''
    if tex and (not quest or mat.name.startswith('VM_')):
        folder = OUT/'Textures'; folder.mkdir(exist_ok=True)
        filename = re.sub(r'[^a-zA-Z0-9_-]', '_', mat.name)+'.png'
        tex.image.save_render(str(folder/filename), scene=source)
        target = ('Assets/TheHucer/Scene06/Textures/' if quest else 'Assets/TheHucer/Scene02/Textures/')+filename
    material_specs[mat.name] = {'name': mat.name, 'color': color, 'texture': target, 'glass': 'glass' in mat.name.lower() or 'clear' in mat.name.lower()}

# Poses are measured from the blackboard wall in the Unity classroom.
# Move only the seven selected instances in room 505. Other rooms share their source collection.
ritual_tables={
    'R10_C1':(5.36,3.98,112),
    'R6_C1': (5.73,7.70,90),
    'R3_C1': (4.13,11.43,38),
    'R3_C4': (-1.53,11.43,-38),
    'R6_C4': (-3.13,7.70,-90),
    'R5_C2': (1.30,7.937,0),
    'R5_C3': (1.30,7.463,180),
}
ritual_count=0
def realize(obj, parent, prefix):
    global ritual_count
    if obj.hide_render or obj.name == 'ROOM_506_SMALL': return
    matrix = parent @ obj.matrix_local
    label = prefix + obj.name
    ritual_room=quest and 'INST_ROOM_505_' in label
    if ritual_room and obj.name.startswith('INST_LARGE_Desk_'):
        key=obj.name.split('Desk_')[-1]
        if key not in ritual_tables: return
        x,z,yaw=ritual_tables[key]
        matrix=datum.inverted() @ Matrix.Translation((-x,-z,0)) @ Matrix.Rotation(math.radians(-yaw),4,'Z')
        ritual_count+=1
    if quest and obj.type=='FONT' and obj.name.startswith('VM_F') and 'KHẨU TRANG' in obj.data.body:
        obj.data.body='THANH NĂNG LƯỢNG  •  H1'
        bpy.context.view_layer.update()
    if obj.instance_collection:
        objects = set(obj.instance_collection.objects)
        offset = Matrix.Translation(-obj.instance_collection.instance_offset)
        for child in objects:
            if child.parent not in objects: realize(child, matrix @ offset, label+'_')
    elif obj.type in {'MESH', 'FONT', 'CURVE'}:
        mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(deps))
        # Several authored stair solids have inward top faces; PhysX ignores them from above.
        bm = bmesh.new(); bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00001)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces)); bm.to_mesh(mesh); bm.free()
        if re.fullmatch(r'SM_H1_UStair_F\d+_(?:Landing[12]|LevelArrival)_M_H1_Stair_CreamTerrazzo', obj.name):
            join_landing_trim(mesh.vertices)
        mesh.transform(datum @ matrix)
        # The teacher's desk and chair are baked into these two wood meshes.
        if ritual_room and obj.name in ('SM_H1_Classroom_LARGE_M_F6_LobbyDarkWood','SM_H1_Classroom_LARGE_M_F6_WornWood'):
            assert all(v.co.x < -4 and v.co.y > -2 for v in mesh.vertices)
            mesh.transform(Matrix.Translation((4.0,-.55,0)))
        parent_name = obj.parent.name if obj.parent else ''
        door = None
        if parent_name.startswith(('HINGE_H1_Staff_F1_', 'HINGE_H1_Sanh_Front_B', 'HINGE_H1_Sanh_RearExit_REVISED_', 'HINGE_H1_Sanh_SouthCorridor_')):
            door = parent_name.replace('HINGE_H1_', '').replace('Sanh_', '').replace('_REVISED', '')
            moving[door] = datum @ obj.parent.matrix_world.translation
        elif obj.name in ('SM_H1_Sanh_NorthGate_CLOSED','SM_SEC_IndependentAccordion_LEFT_STAIR','SM_SEC_IndependentAccordion_RIGHT'):
            door = 'Fold_' + {'SM_H1_Sanh_NorthGate_CLOSED':'Lobby','SM_SEC_IndependentAccordion_LEFT_STAIR':'Left','SM_SEC_IndependentAccordion_RIGHT':'Right'}[obj.name]
            moving[door] = Vector(((max if door=='Fold_Right' else min)(v.co.x for v in mesh.vertices),0,0))
        if quest:
            keymatch=re.search(r'HINGE_(404|207|603)_(FRONT|REAR)_([LR])_',label)
            if keymatch:
                door=keymatch[0][6:-1]
                moving[door]=datum@bpy.data.objects['HINGE_'+door].matrix_world.translation
        if any(k in label for k in ['Sanh_Front', 'RearExit', 'INDEPENDENT_GATE']):
            diagnostics.append(label)
        grille=quest and 'INST_F5_CorridorBay_' in label and 'CAGED_' in obj.name and obj.name.endswith('_M_F6_WarmWhitePVC')
        uv = mesh.uv_layers.active
        for poly in mesh.polygons:
            mat = mesh.materials[poly.material_index] if len(mesh.materials) > poly.material_index else None
            if mat is None: continue
            register(mat)
            group = 'Stairs' if any(k in label for k in ['UStair', 'ContinuousRail', 'SEC_']) else 'Building'
            level = max(1, min(6, int(math.floor((min(mesh.vertices[mesh.loops[i].vertex_index].co.z for i in poly.loop_indices) + 15.16 - .70) / 3.6)) + 1))
            cell = int(math.floor((sum(mesh.vertices[mesh.loops[i].vertex_index].co.y for i in poly.loop_indices) / len(poly.loop_indices) + 81.6) / 24))
            key = ('Leaf_'+door+'__' if door else f'F{level}_C{cell}_{group}', mat.name)
            # Isolate the upper lattice, leaving the solid parapet and its cap in the building mesh.
            if grille and all(mesh.vertices[i].co.x>7.7 and mesh.vertices[i].co.z>.97 for i in poly.vertices):
                key=('FlashbackGrille505',mat.name)
            vertices, faces, uvs = batches.setdefault(key, ([], [], []))
            start = len(vertices)
            for loop in poly.loop_indices:
                vertices.append(tuple(mesh.vertices[mesh.loops[loop].vertex_index].co))
                uvs.append(tuple(uv.data[loop].uv) if uv else (0, 0))
            faces.append(tuple(range(start, len(vertices))))
        bpy.data.meshes.remove(mesh)
    for child in obj.children: realize(child, matrix, prefix)

def visible_objects(collection):
    if collection.hide_render or collection.hide_viewport or collection.name.startswith('H1_ARCHIVE'): return set()
    result = set(collection.objects)
    for child in collection.children: result |= visible_objects(child)
    return result
objects = visible_objects(source.collection)
for obj in objects:
    if obj.parent not in objects: realize(obj, Matrix.Identity(4), '')
if quest:
    assert ritual_count==7, ritual_count
    assert ('FlashbackGrille505','M_F6_WarmWhitePVC') in batches
# Clip static faces globally: the lower ceiling and upper floor are in separate batches.
cleaned, surface_report = clean_surfaces(batches)
assert cleaned.keys() == batches.keys() and all(faces for _,faces,_ in cleaned.values()), 'H1 mesh names changed'
batches = cleaned
export_objects = []
assert len(moving)==(33 if quest else 21), sorted(moving)
for door, pivot in moving.items():
    obj=bpy.data.objects.new('Pivot_'+door,None);obj.location=pivot;export_scene.collection.objects.link(obj);export_objects.append(obj)
for (group, name), (verts, faces, uvs) in batches.items():
    mesh = bpy.data.meshes.new(group+'_'+name); mesh.from_pydata(verts, [], faces)
    mesh.materials.append(bpy.data.materials[name]); uv = mesh.uv_layers.new()
    for i, value in enumerate(uvs): uv.data[i].uv = value
    mesh.update()
    obj = bpy.data.objects.new(mesh.name, mesh); export_scene.collection.objects.link(obj); export_objects.append(obj)
for name, position in [('Origin',(0,0,0)),('X',(1,0,0)),('Y',(0,1,0)),('Z',(0,0,1))]:
    obj = bpy.data.objects.new('Night_Anchor_'+name, None); obj.location = position; export_scene.collection.objects.link(obj); export_objects.append(obj)
gate = bpy.data.objects['SM_SEC_IndependentAccordion_LEFT_STAIR'].evaluated_get(deps)
points = [gate.matrix_world@v.co for v in gate.data.vertices]
gate_center = Vector(tuple((min(p[i] for p in points)+max(p[i] for p in points))/2 for i in range(3)))
anchor = bpy.data.objects.new('Night_Anchor_SecondaryGate_LookAt', None)
anchor.location = datum@gate_center; export_scene.collection.objects.link(anchor); export_objects.append(anchor)
bpy.ops.object.select_all(action='DESELECT')
for obj in export_objects: obj.select_set(True)
bpy.context.view_layer.objects.active = export_objects[0]
bpy.ops.export_scene.fbx(filepath=str(OUT/('H1_Search.fbx' if quest else 'H1_NightRoute.fbx')), use_selection=True, object_types={'MESH','EMPTY'},
    axis_forward='-Z', axis_up='Y', bake_anim=False, path_mode='STRIP', use_mesh_modifiers=True)
(OUT/'materials.json').write_text(json.dumps({'materials':list(material_specs.values())}, indent=2), encoding='utf-8')
doors=[]
for number in range(101,610):
    if number%100 not in range(1,10) or number==506:continue
    for side in ['FRONT','REAR']:
        left=bpy.data.objects.get(f'HINGE_{number}_{side}_L');right=bpy.data.objects.get(f'HINGE_{number}_{side}_R')
        if left and right:
            p=(left.matrix_world.translation+right.matrix_world.translation)/2
            doors.append({'id':f'{number}_{side}','position':{'x':-p.x,'y':p.z-15.16,'z':-(p.y-81.6)}})
(OUT/'closed_classroom_doors.json').write_text(json.dumps({'doors':doors},indent=2),encoding='utf-8')
assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == source_hash, 'H1 source changed during export; export again from the latest saved file.'
report = {'sourceUnchanged': True, 'sourceSHA256': source_hash, 'secondaryGateLookAt': list(gate_center), 'meshes':len(batches), 'vertices':sum(len(v[0]) for v in batches.values()),
          'materials':len(material_specs), 'mainExitGroups':4, 'secondaryExitGroups':2, 'doorParts':len(diagnostics)}
report['surfaces'] = surface_report
if not quest and '--output-dir' not in sys.argv:
    (BASE/'scripts/scene2_export_validation.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
(OUT/'source_export_validation.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('SCENE02_EXPORT_OK',json.dumps(report))
