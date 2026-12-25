import sys, struct, pathlib
sys.path.insert(0,str(pathlib.Path("checks/modules").resolve()))
import bpy
from mathutils import Vector
src=pathlib.Path("checks/source").resolve()
def visit(name):
    if name=="katana":
        bpy.ops.wm.open_mainfile(filepath=str(src/"katana.blend"),load_ui=False,use_scripts=False)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(src/(name+".glb")))
    print(name, "animation clips:",len(bpy.data.actions))
    bake(name)
def bake(name):
    colors={'Gold':0xffbc2a,'Blue':0x2074ff,'Silver':0xe1e7f2,'Graphite':0x262533,'green light':0x39ffd4,'metall':0xcdd4ea,'GOLD':0xf0af42,'green lenta':0x0d807d,'demon':0xb12138,'pink metall':0xb3577c,'eyes':0x43ffd7,'black kv':0x201c30,'teeth':0xf2eee6,'dark pink mouth':0x4c0d26}
    data=bytearray()
    mag=bytearray()
    for ob in bpy.context.scene.objects:
        if ob.type!='MESH' or not ob.material_slots:continue
        # Exclude the separate display stand and scabbard behind the blade.
        if name=='katana' and max((ob.matrix_world@Vector(v)).y for v in ob.bound_box)>.68:continue
        mesh=ob.data
        mesh.calc_loop_triangles()
        mat=ob.matrix_world
        uv=mesh.uv_layers.active
        for tri in mesh.loop_triangles:
            c=colors.get(ob.material_slots[tri.material_index].name.strip(),0xffffff)
            for loop in tri.loops:
                x,y,z=mat@mesh.vertices[mesh.loops[loop].vertex_index].co
                nx,ny,nz=(mat.to_3x3().inverted().transposed()@mesh.corner_normals[loop].vector).normalized()
                u,v=uv.data[loop].uv if uv and name=='gun' else (0,0)
                if name=='gun':
                    point=(-y-22.282,z-.089,x-91.377)
                    normal=(-ny,nz,nx)
                else:
                    point=(x,z,y)
                    normal=(nx,nz,ny)
                dst=mag if name=='gun' and 'Magazine' in ob.name else data
                dst.extend(struct.pack('<8fI',*point,*normal,u,1-v,c))
    if name=='gun':pathlib.Path('assets/reavermag.mesh').write_bytes(mag)
    print(name,len(data)//108)
    pathlib.Path('assets/'+name+'.mesh').write_bytes(data)
for name in (sys.argv[1:] or ['gun','knife','katana']):visit(name)
