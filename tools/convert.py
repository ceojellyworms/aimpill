import sys, os, struct, pathlib
sys.path.insert(0,str(pathlib.Path("checks/modules").resolve()))
import bpy,numpy as np
from mathutils import Vector
src=pathlib.Path("checks/source").resolve()
def visit(name):
    if name=="katana":
        bpy.ops.wm.open_mainfile(filepath=str(src/"katana.blend"),load_ui=False,use_scripts=False)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(src/(name+".glb")))
    print(name, "ACTIONS",[(a.name,list(a.frame_range))for a in bpy.data.actions][:20])
    print("IMAGES",[(i.name,i.size[:],bool(i.packed_file))for i in bpy.data.images][:15])
    print("MATERIAL",[(m.name,list(m.diffuse_color))for m in bpy.data.materials][:14])
    for ob in list(bpy.context.scene.objects)[:35]:
        if ob.type=="ARMATURE": print([(b.name,tuple(round(q,3)for q in ob.matrix_world@b.head_local))for b in ob.data.bones][:20])
        if ob.type!="MESH": continue
        coords=np.array([list(ob.matrix_world@Vector(v))for v in ob.bound_box])
        print(ob.name,len(ob.data.vertices),coords.min(0).round(4),coords.max(0).round(4),[m.name for m in ob.material_slots])
for name in ['gun','knife','katana']:visit(name)
