import bpy, json, struct, math
from pathlib import Path
from mathutils import Matrix,Vector
out=Path(__file__).resolve().parents[1]/'PhongTro_8m2'
s=bpy.context.scene
assert s.name.startswith('Phong tro')
hinges=[o for o in s.objects if o.name.startswith('BAN_LE')]
assert len(hinges)==2
for f in [1,18,36]:
 s.frame_set(f);bpy.context.view_layer.update()
 for h in hinges:
  pts=[o.matrix_world@v.co for o in h.children for v in o.data.vertices]
  if f==36:
   if 'WC' in h.name:assert max(v.x for v in pts)<3.82 and min(v.y for v in pts)>.1 and max(v.x for v in pts)>3.58
   else:assert -1.58<min(v.y for v in pts)<-.9 and max(v.y for v in pts)<0
s.frame_set(1);bpy.context.view_layer.update()
assert abs(s['living_area_m2']-8)<.01
assert all(i.packed_file for i in bpy.data.images if i.source=='FILE' and i.users)
assert abs(math.hypot(*bpy.data.objects['Tam nen 23 inch'].dimensions[1:])/.0254-23)<.001
print('BLEND_OK',s['living_area_m2'],s['bathroom_area_m2'])
# Group repeated static details by material and furniture group on the in-memory export copy.
deps=bpy.context.evaluated_depsgraph_get()
batches={};tints={}
for o in list(s.objects):
 if o.type!='MESH':continue
 ev=o.evaluated_get(deps);me=ev.to_mesh();M=o.matrix_local
 group=o.users_collection[0].name.split(' | ')[-1]
 if o.parent:group=o.parent.name
 if group=='Ban hoc go den' and ('ghe' in o.name or 'Tu lung' in o.name):group='Ghe'
 for f in me.polygons:
  m=me.materials[f.material_index]
  vs,fs,uvs=batches.setdefault((group,m,o.parent),([],[],[]));start=len(vs)
  for li in f.loop_indices:
   vs.append(tuple(M@me.vertices[me.loops[li].vertex_index].co));uvs.append(tuple(me.uv_layers.active.data[li].uv))
  fs.append(tuple(range(start,len(vs))))
 ev.to_mesh_clear()
for m in bpy.data.materials:
 if not m.node_tree:continue
 nt=m.node_tree;p=next((n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'),None)
 if not p:continue
 t=next((n for n in nt.nodes if n.type=='TEX_IMAGE'),None)
 if t:
  nt.links.new(t.outputs[0],p.inputs['Base Color']);tints[m.name]=list(m.diffuse_color)
 if m.name in ['Kinh trong','Kinh mo']:
  nt.links.new(p.outputs[0],next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL').inputs[0])
  p.inputs['Transmission Weight'].default_value=0;p.inputs['Alpha'].default_value=.115 if m.name=='Kinh trong' else .83
bpy.ops.object.select_all(action='DESELECT')
for h in hinges:h.select_set(True)
for (name,m,parent),(vs,fs,uvs) in batches.items():
 me=bpy.data.meshes.new(name+' | '+m.name);me.from_pydata(vs,[],fs);me.materials.append(m);u=me.uv_layers.new()
 for i,uv in enumerate(uvs):u.data[i].uv=uv
 me.update();o=bpy.data.objects.new(me.name,me);s.collection.objects.link(o);o.parent=parent;o.select_set(True)
bpy.context.view_layer.update()
path=out/'PhongTro_8m2.glb'
bpy.ops.export_scene.gltf(filepath=str(path),export_format='GLB',use_selection=True,export_animations=True,export_extras=True,export_yup=True,export_animation_mode='ACTIONS')
raw=path.read_bytes();n=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+n])
for m in doc['materials']:
 pbr=m['pbrMetallicRoughness']
 if m['name'] in tints:
  assert 'baseColorTexture' in pbr
  pbr['baseColorFactor']=tints[m['name']]
 if m['name'] in ['Kinh trong','Kinh mo']:m['alphaMode']='BLEND'
data=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode();data+=b' '*(-len(data)%4)
raw=raw[:8]+struct.pack('<II',len(raw)+len(data)-n,len(data))+b'JSON'+data+raw[20+n:]
assert len(doc['images'])>=4 and all('bufferView' in v for v in doc['images'])
assert len(doc['animations'])>=1
path.write_bytes(raw)
print('GAME_OK',len(doc['meshes']),len(doc['images']),[a['name'] for a in doc['animations']],sum(doc['accessors'][p['indices']]['count']//3 for m in doc['meshes'] for p in m['primitives']))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(path))
print('REIMPORT_OK',len(bpy.context.scene.objects),len(bpy.data.images))

