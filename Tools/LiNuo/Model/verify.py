"""Round-trip the generated FBX to catch missing morph, UV, rig or material data."""
import bpy
from pathlib import Path
import sys
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).parent))
sys.dont_write_bytecode=True
from convert import point, SLOTS, Pmx


def verify_expression_defaults(path, morphs):
    # The importer can ignore one of the two FBX defaults. Check both on disk.
    from io_scene_fbx import parse_fbx

    def child(parent, tag):
        return next(node for node in parent.elems if node.id == tag)

    tree, _ = parse_fbx.parse(path)
    nodes = child(tree, b'Objects').elems
    channels = [n for n in nodes if n.id == b'Deformer' and n.props[-1] == b'BlendShapeChannel']
    mesh, = [n for n in nodes if n.id == b'Geometry' and n.props[-1] == b'Mesh']
    properties = {p.props[0]: p.props[-1] for p in child(mesh, b'Properties70').elems if p.id == b'P'}
    expected = {name.encode('utf-8') for name, _ in morphs}
    assert len(channels) == len(expected)
    assert {c.props[1].split(b'\0', 1)[0] for c in channels} == expected
    for channel in channels:
        name = channel.props[1].split(b'\0', 1)[0]
        default, = child(channel, b'DeformPercent').props
        assert default == 0.0 and properties.get(name) == 0.0, (name, default, properties.get(name))
    print('Neutral FBX channels and mesh properties', len(channels))


source, dest = sys.argv[sys.argv.index('--')+1:]
pmx = Pmx(source)
verify_expression_defaults(dest, pmx.morphs)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(Path(dest).resolve()), use_custom_normals=True)
body, = [obj for obj in bpy.context.scene.objects if obj.type=='MESH']
rig, = [obj for obj in bpy.context.scene.objects if obj.type=='ARMATURE']
m=body.data
print(len(m.vertices),len(m.polygons),len(rig.data.bones),len(m.shape_keys.key_blocks))
print('body',body.matrix_world,'rig',rig.matrix_world)
print('materials',[s.name for s in body.material_slots])
assert len(m.vertices)==len(pmx.vertices)
assert len(m.polygons)*3==len(pmx.indices)
assert len(rig.data.bones)==len(pmx.bones)
assert len(m.shape_keys.key_blocks)==1+len(pmx.morphs)
assert all(m.shape_keys.key_blocks[name].value == 0.0 for name, _ in pmx.morphs)
assert body.parent == rig
for name, _, _, parent in pmx.bones:
    actual = rig.data.bones[name].parent
    assert (actual.name if actual else None) == (pmx.bones[parent][0] if parent >= 0 else None), name
assert [s.name for s in body.material_slots]==[f'M{i:02}_{s}' for i,s in enumerate(SLOTS)]
for i,slot in enumerate(pmx.slots):
    assert sum(1 for p in m.polygons if p.material_index==i)==slot[-1]//3

def check(label, magnitude, tolerance=1e-5):
    print(label,magnitude)
    assert magnitude<tolerance, label

check('position',max((body.matrix_world @ v.co-Vector(point(pmx.vertices[i][0]))).length for i,v in enumerate(m.vertices)))
check('bone',max((rig.matrix_world @ rig.data.bones[name].head_local-Vector(point(pos))).length for name,_,pos,parent in pmx.bones))
check('morph', max((body.matrix_world.to_3x3() @ (m.shape_keys.key_blocks[name].data[i].co-m.vertices[i].co)-Vector(point(d))).length for name,offsets in pmx.morphs for i,d in offsets))
uv=m.uv_layers.active.data
check('UV',max(abs(uv[i].uv.x-pmx.vertices[l.vertex_index][2][0])+abs(1-uv[i].uv.y-pmx.vertices[l.vertex_index][2][1]) for i,l in enumerate(m.loops)))
check('weight', max(abs(sum(g.weight for g in v.groups)-1) for v in m.vertices),.001)
assert m.has_custom_normals
check('normal mean',sum((body.matrix_world.to_3x3() @ m.corner_normals[i].vector-Vector(point(pmx.vertices[l.vertex_index][1],1))).length for i,l in enumerate(m.loops))/len(m.loops),.002)
print('PASS')

