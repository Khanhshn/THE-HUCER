"""Run in Blender background, pass the Unity project path following --. Originals stay untouched."""
from pathlib import Path
import bpy, sys, json, math, shutil
from mathutils import Vector
base=Path(__file__).resolve().parents[1]
out=Path(sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else Path(__file__).resolve().parents[2])/'Assets/TheHucer/Scene05'
out.mkdir(parents=True,exist_ok=True)
manifest={}
def load(file):
    bpy.ops.wm.open_mainfile(filepath=str(base/file))
    bpy.context.scene.frame_set(1)
    return bpy.context.scene
def export(tag,items):
    bpy.ops.object.select_all(action='DESELECT')
    for o in items:
        o.select_set(True)
        for slot in o.material_slots:
            m=slot.material
            if not m or m.name in manifest:continue
            tex=''
            nodes=m.node_tree.nodes if m.node_tree else []
            img=next((n.image for n in nodes if n.type=='TEX_IMAGE'),None)
            if img:
                tex='T'+str(len(manifest))+'.png'
                img.file_format='PNG'
                img.save(filepath=str(out/tex))
            manifest[m.name]=dict(name=m.name,color=list(m.diffuse_color),texture=tex)
    bpy.context.view_layer.objects.active=items[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(tag+'.fbx')),use_selection=True,
        object_types={'EMPTY','MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,
        axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP')
def obj(name,mesh=None):
    o=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(o)
    return o
s=load('PhongTro_8m2/PhongTro_8m2.blend')
deps=bpy.context.evaluated_depsgraph_get()
batches={}
for o in list(s.objects):
    if o.type!='MESH':continue
    ev=o.evaluated_get(deps)
    me=ev.to_mesh()
    group='Room'+o.users_collection[0].name[:2]
    if o.parent and 'Cua go' in o.parent.name:group='Entry'
    if o.name=='Tam nen 23 inch':group='Monitor'
    if o.name=='LED':group='PowerLED'
    for f in me.polygons:
        m=me.materials[f.material_index]
        vs,fs,uvs=batches.setdefault((group,m),([],[],[]))
        start=len(vs)
        for li in f.loop_indices:
            v=o.matrix_world@me.vertices[me.loops[li].vertex_index].co
            vs.append(tuple(v))
            uvs.append(((2.188+.2546-v.y)/.5092,(v.z-.9618)/.2864) if group=='Monitor' else tuple(me.uv_layers.active.data[li].uv))
        fs.append(tuple(range(start,len(vs))))
    ev.to_mesh_clear()
parts=[]
for i,((group,m),(vs,fs,uvs)) in enumerate(batches.items()):
    me=bpy.data.meshes.new(group)
    me.from_pydata(vs,[],fs)
    me.materials.append(m)
    u=me.uv_layers.new()
    for j,uv in enumerate(uvs):u.data[j].uv=uv
    me.update()
    parts.append(obj(group+'_'+str(i),me))
for axis,v in zip('XYZ',[(1,0,0),(0,1,0),(0,0,1)]):
    o=obj('Axis'+axis);o.location=v;parts.append(o)
export('Room',parts)
s=load('Characters3D/TRANG/Trang_FullRig.blend')
export('Trang',[o for o in s.objects if o.name.startswith('Trang_') or o.name=='TRANG_RIG'])
s=load('Characters3D/MINH_PHONE/Minh_Phone.blend')
parts=[o for o in s.objects if o.type=='MESH' and o.name in ('Minh_Phone','Screen_UI','Pineapple_Bitten')]
# Local phone coordinates in millimetres, front is -Z. Closed, tapered rings for Minh's grip.
def mat(name,rgb):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);return m
skin=mat('Hand',(.47,.327,.23));navy=mat('Cuff',(.024,.032,.065));stripe=mat('Trim',(.77,.79,.79))
def loft(name,rings,m,n=10):
    vs=[];fs=[]
    for i,(x,y,z,rx,rz) in enumerate(rings):
        for j in range(n):
            a=math.tau*j/n
            vs.append(((x+rx*math.cos(a))*.001,y*.001,(z+rz*math.sin(a))*.001))
            if i:
                p=(i-1)*n+j;q=(i-1)*n+(j+1)%n
                fs.append((p,p+n,q+n,q))
    fs.extend([tuple(range(n)),tuple(reversed(range(len(vs)-n,len(vs))))])
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.materials.append(m);me.update()
    parts.append(obj(name,me))
loft('Sleeve',[(128,-210,100,48,36),(73,-110,54,39,31),(53,-80,35,35,26),(49,-74,32,32,24)],navy)
loft('Rib',[(57,-87,39,36,27),(55,-83,37,36,27)],stripe)
loft('Palm',[(49,-82,33,30,22),(35,-58,27,32,19),(12,-39,24,39,15),(7,6,22,37,13),(8,19,20,28,9)],skin)
loft('Thumb',[(42,-54,16,12,13),(47,-34,7,12,15),(47,-11,0,10,11),(44,0,-3,8,9),(43,4,-3,5,6)],skin)
for j,y in enumerate([-49,-30,-11,8]):
    loft('Grip'+str(j),[(-25,y,18,12,10),(-36.5,y+5,9,11,14),(-39.5,y+11,4,8,10),(-38.5,y+15,3,6,7),(-37.5,y+17,4,3,4)],skin,8)
glass=bpy.data.objects['Screen_UI']
for name,loc in [('Face',(0,0,min(v.co.z for v in glass.data.vertices))),('Top',(0,glass.dimensions.y/2,0))]:
    o=obj(name);o.location=loc;parts.append(o)
export('Phone',parts)
(out/'Surfaces.json').write_text(json.dumps({'materials':list(manifest.values())},indent=2))
print('C05 export OK',len(manifest))
