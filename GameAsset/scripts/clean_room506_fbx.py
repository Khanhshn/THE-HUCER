"""Blender --background --python clean_room506_fbx.py -- input.fbx output.fbx.

Use the Unity room asset, which has the unshifted desks required by the scene overrides.
Only process static architectural pieces, separately from the removable corridor.
"""
import sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from h1_surfaces import clean_surfaces


def clean_room(objects):
    for prefix in ('INST_ROOM_506_SM_H1_Classroom_SMALL_', 'Hall_'):
        batches = {}
        for o in objects:
            if not o.name.startswith(prefix) or o.type!='MESH': continue
            mesh=o.data
            mat=mesh.materials[0].name
            if mat not in ('M_F6_40cmTilePhoto','M_F6_CeilingPanels','M_F6_WarmWhitePVC','M_F6_PaleBlueGreyPlaster','M_F6_CorridorLowerGrey','M_F6_CeilingGrid','M_F6_OffWhiteSteel','M_F6_DarkSteel'):continue
            assert len(mesh.materials)==1
            uv=mesh.uv_layers.active
            batches[o.name,mat]=([tuple(o.matrix_world@mesh.vertices[l.vertex_index].co) for l in mesh.loops],
                                 [tuple(p.loop_indices) for p in mesh.polygons],
                                 [tuple(uv.data[l.index].uv) if uv else (0,0) for l in mesh.loops])
        fixed,report=clean_surfaces(batches)
        assert fixed.keys()==batches.keys() and clean_surfaces(fixed)[1]['coplanarPairs']==0
        for key,(verts,faces,tex) in fixed.items():
            if (verts,faces,tex)==batches[key]: continue
            obj=bpy.data.objects[key[0]]
            inv=obj.matrix_world.inverted()
            mesh=obj.data
            mesh.clear_geometry()
            mesh.from_pydata([inv@Vector(p) for p in verts],[],faces)
            uv=mesh.uv_layers.active or mesh.uv_layers.new()
            for i,t in enumerate(tex):uv.data[i].uv=t
            mesh.update()
        print('ROOM_SURFACES',prefix,report)


if __name__ == '__main__':
    source, destination = map(Path,sys.argv[sys.argv.index('--')+1:])
    assert source.resolve()!=destination.resolve()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    # Blender's FBX reader shortens long desk and door names. Unity's prefab
    # overrides depend on the original model paths, including the hidden row.
    from io_scene_fbx import parse_fbx
    tree, _ = parse_fbx.parse(str(source))
    nodes = {e.id:e.elems for e in tree.elems}
    names = {e.props[0]:e.props[1].split(b'\0')[0].decode() for e in nodes[b'Objects']
             if e.id in (b'Model',b'Geometry')}
    for link in nodes[b'Connections']:
        _,child,parent = link.props[:3]
        if child in names and parent in names:
            mesh = bpy.data.meshes.get(names[child])
            if mesh:
                obj = next(o for o in bpy.context.scene.objects if o.data == mesh)
                obj.name = names[parent]
                assert obj.name == names[parent]
    clean_room(bpy.context.scene.objects)
    bpy.ops.export_scene.fbx(filepath=str(destination),object_types={'MESH','EMPTY'},
        axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
