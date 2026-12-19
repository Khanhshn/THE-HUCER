"""Blender background export. Preserve both authored gestures, then settle into the original standing pose."""
from pathlib import Path
import json
import bpy

source = Path(__file__).resolve().parents[1] / "Characters3D" / "LAO_CONG_C04"
destination = Path(__file__).resolve().parents[2]/'Assets/TheHucer/Scene04'
destination.mkdir(parents=True, exist_ok=True)
rig = "C04_LaoCong_RIG"

bpy.ops.wm.open_mainfile(filepath=str(source / "Co_Lao_Cong_C04.blend"))
bpy.context.scene.frame_set(1)
rest = {b.name: b.matrix_basis.copy() for b in bpy.data.objects[rig].pose.bones}

bpy.ops.wm.open_mainfile(filepath=str(source / "C04_Hai_Dang_Thoai_v03.blend"))
scene = bpy.context.scene
scene.frame_end = 49
scene.frame_set(25)
actor = bpy.data.objects[rig]
for bone in actor.pose.bones:
    bone.matrix_basis = rest[bone.name]
    for prop in ("location", "rotation_quaternion" if bone.rotation_mode == 'QUATERNION' else "rotation_euler", "scale"):
        bone.keyframe_insert(data_path=prop, frame=49)
keys = bpy.data.objects["Co_lao_cong"].data.shape_keys
if keys:
    for key in list(keys.key_blocks)[1:]:
        key.value = 0
        key.keyframe_insert(data_path="value", frame=49)

bpy.ops.object.select_all(action='DESELECT')
colors = {}
for name in (rig, "Co_lao_cong", "Khan_hoa", "Non_la"):
    obj = bpy.data.objects[name]
    obj.select_set(True)
    for slot in obj.material_slots:
        m = slot.material
        colors[m.name] = list(m.diffuse_color)
for frame in (1, 25, 49):
    scene.frame_set(frame)
    print("POSE", frame, [tuple(round(c,3) for c in actor.pose.bones[b].head) for b in ("LeftHand", "RightHand", "Head")])
scene.frame_set(1)
(destination / "CleanerColors.json").write_text(json.dumps({"materials": [{"name": k, "color": v} for k,v in colors.items()]},indent=2))
bpy.context.view_layer.objects.active = actor
bpy.ops.export_scene.fbx(filepath=str(destination / "Cleaner.fbx"), use_selection=True,
    object_types={'ARMATURE','MESH'}, use_armature_deform_only=True, add_leaf_bones=False,
    axis_forward='-Z', axis_up='Y', bake_anim=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=False, bake_anim_simplify_factor=0, bake_anim_step=1)
