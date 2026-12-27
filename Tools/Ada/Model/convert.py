"""Blender background conversion, PMX 2.0 -> one skinned FBX for URP."""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'LiNuo/Model'))
sys.dont_write_bytecode = True
from pmx import Pmx

SLOTS = ('Face Iris Sclera IrisHL EyeShadow BrowLash Mouth Skin Cloth1 Cloth2 Hair HairShadow').split()


def point(p, scale=.08):
    x, y, z = p
    return -x*scale, -z*scale, y*scale


def convert(model, dest):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert [slot[0] for slot in model.slots] == [
        '面','目','目白','目HL','目影','睫眉','口内','Body','Cloth1','Cloth2','发','发影']
    assert len({bone[0] for bone in model.bones})==len(model.bones)
    assert all(0 <= parent < len(model.bones) or parent == -1 for _,_,_,parent in model.bones)
    mesh = bpy.data.meshes.new('AdaMesh')
    body = bpy.data.objects.new('AdaMesh', mesh)
    bpy.context.scene.collection.objects.link(body)
    # PMX and Unity use a left-handed space; invert winding in Blender.
    triangles = [(a,c,b) for a,b,c in zip(*[iter(model.indices)]*3)]
    mesh.from_pydata([point(v[0]) for v in model.vertices], [], triangles, shade_flat=False)
    assert len(mesh.polygons)==len(triangles)
    uv = mesh.uv_layers.new(name='UV0')
    uv.data.foreach_set('uv', [k for tr in triangles for i in tr
                               for k in (model.vertices[i][2][0],1-model.vertices[i][2][1])])
    mesh.normals_split_custom_set_from_vertices([point(v[1],1) for v in model.vertices])
    slots = []
    for i,(_,_,texture,color,flags,start,count) in enumerate(model.slots):
        material = bpy.data.materials.new(f'M{i:02}_{SLOTS[i]}')
        material.diffuse_color = color
        mesh.materials.append(material)
        slots.extend([i]*(count//3))
    mesh.polygons.foreach_set('material_index',slots)
    mesh.update()
    assert mesh.has_custom_normals

    data = bpy.data.armatures.new('AdaRig')
    rig = bpy.data.objects.new('AdaRig', data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    bones = []
    for name,_,pos,_ in model.bones:
        bone = data.edit_bones.new(name)
        bone.head = point(pos)
        bone.tail = bone.head.copy()
        bone.tail.y += .012
        bones.append(bone)
    for i,(_,_,_,parent) in enumerate(model.bones):
        if parent >= 0:
            bones[i].parent = bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    body.parent = rig
    body.modifiers.new('Skin', 'ARMATURE').object = rig
    groups = [body.vertex_groups.new(name=b[0]) for b in model.bones]
    for i,(_,_,_,weights,_) in enumerate(model.vertices):
        for bone, weight in weights:
            groups[bone].add([i],weight,'ADD')
    body.shape_key_add(name='Basis',from_mix=False)
    for name, offsets in model.morphs:
        key = body.shape_key_add(name=name,from_mix=False)
        # Blender writes this value to both the FBX channel and the mesh property.
        # PMX offsets define expression targets. The rest pose uses none of them.
        key.value = 0.0
        for vertex, delta in offsets:
            key.data[vertex].co = [a+b for a,b in zip(point(model.vertices[vertex][0]),point(delta))]
    bpy.context.view_layer.update()
    result = bpy.ops.export_scene.fbx(
        filepath=str(dest), object_types={'MESH','ARMATURE'}, use_mesh_modifiers=False,
        bake_anim=False, add_leaf_bones=False, apply_scale_options='FBX_SCALE_UNITS',
        mesh_smooth_type='OFF', axis_forward='-Z',axis_up='Y')
    assert 'FINISHED' in result
    print('Ada FBX',len(mesh.vertices),'vertices',len(mesh.polygons),'triangles',
          len(data.bones),'bones',len(model.morphs),'shapes',len(mesh.materials),'materials')


if __name__=='__main__':
    source, dest = sys.argv[sys.argv.index('--')+1:]
    convert(Pmx(source), Path(dest).resolve())

