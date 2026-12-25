from pathlib import Path
import sys,zipfile,struct,json
sys.path.insert(0,str(Path("checks/modules").resolve()))
import bpy,numpy as np
from mathutils import Vector, Matrix
folder=Path.home()/'Downloads'
out=Path('checks/source')
def load(tag):
    name={'jett':'jett-valorant.zip','clove':'clove-valorant.zip','prelude':'prelude-vandal-blue.zip','ghost':'hush_ghost_-_valorant.glb','revolver':'pistol-revolver.glb'}[tag]
    data=(folder/name).read_bytes()
    if name.endswith('.zip'):
        with zipfile.ZipFile(folder/name) as z:data=z.read(next(f for f in z.namelist() if f.endswith('.glb')))
    path=out/(tag+'.glb')
    path.write_bytes(data)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path.resolve()))
    scene=bpy.context.scene
    jsize=struct.unpack_from('<I',data,12)[0]
    meta=json.loads(data[20:20+jsize])
    for key,index in {'jett':[('jett',1)],'clove':[('clove',3)],'prelude':[('prelude',0),('mag',2)],'ghost':[('ghost',0),('silencer',2)]}.get(tag,[]):
        image=meta['images'][index]
        view=meta['bufferViews'][image['bufferView']]
        start=28+jsize+view.get('byteOffset',0)
        print(key,image.get('name'),image['mimeType'])
        Path('assets',key+'.png').write_bytes(data[start:start+view['byteLength']])
    return scene

import math
out.mkdir(exist_ok=True,parents=True)
for tag in ['jett','clove','prelude','ghost','revolver']:
    scene=load(tag)
    hands=tag in ('jett','clove')
    meshes=[o for o in scene.objects if o.type=='MESH']
    parts={}
    if hands:
        arm=next(o for o in scene.objects if o.type=='ARMATURE')
        meshes=[max(meshes,key=lambda m:len(m.data.vertices))]
    for side in ('L','R','loose') if hands else ('',):
        relaxed=side=='loose'
        if relaxed:side='L'
        if hands:
            def bone(b): return arm.matrix_world@arm.data.bones[side+'_'+b].head_local
            origin=bone('Hand')
            Z=(origin-bone('Elbow')).normalized()
            Y=bone('Index1')-bone('Pinky1')
            Y=(Y-Z*Y.dot(Z)).normalized()
            X=Z.cross(Y).normalized()
            sign=1 if side=='L' else -1
            if (bone('Thumb1')-origin).dot(X)*sign<0:X=-X
            basis=Matrix((X,Y,Z))
        for o in meshes:
            m=o.data
            norm=o.matrix_world.to_3x3().inverted().transposed()
            uv=m.uv_layers.active
            pos=[]
            for v in m.vertices:
                p=o.matrix_world@v.co
                x,y,z=p
                if hands:
                    x,y,z=basis@(p-origin)
                    if z<-.27 or x*x+y*y>(.135 if z>0 else .084)**2:
                        pos.append(None);continue
                    if z<0:z*=2.6
                    # Bend the resting mesh around a grip. Preserve radial offsets from the bone axis.
                    if z>.068 and not relaxed:
                        u=z-.068
                        dist=max(0,u-.03)
                        radius=.035
                        delta=sign*x-(.33*dist+3.4*dist*dist)
                        angle=min(3.78,u*1.04/radius)
                        influence=1-min(1,max(0,(sign*x-.035)/.025))*min(1,max(0,(.119-z)/.02))
                        x=x*(1-influence)+influence*sign*(radius-(radius-delta)*math.cos(angle))
                        z=z*(1-influence)+influence*(.068+(radius-delta)*math.sin(angle))
                        y*=1-.28*min(1,u/.07)
                    if y>.045:
                        y=.045+(y-.045)*.45
                    pos.append((x*.90,y*.88,z-.061))
                elif tag=='prelude':pos.append((195.382-y,z-.089,x-89.91))
                elif tag=='ghost':pos.append((-y*.103,(z-1.91)*.103,(x+.52)*.103))
                else:pos.append((y*.258,(z-.27)*.258,(.4-x)*.258))
            for tri in m.loop_triangles:
                if any(pos[i] is None for i in tri.vertices):continue
                mat=o.material_slots[tri.material_index].name
                color=0xffffff
                if hands:
                    if tri.material_index!=int(tag=='clove'):continue
                    part=tag+('Open' if relaxed else side)
                else:
                    part={'Prelude-Vandal-Blue-Main':'prelude','Prelude-Vandal-Blue-Mag-Mat':'mag','Prelude-Vandal-Blue-Emmisive':'blue','Luger_S0_MI':'ghost','Tritium_MI':'sight','Silencer_S0_3P_MI':'silencer','black':'revolver','gray':'revolver'}.get(mat)
                    if not part:continue
                    color={'black':0x333943,'gray':0x9ca2aa,'Tritium_MI':0x7affcc,'Prelude-Vandal-Blue-Emmisive':0x339aff}.get(mat,0xffffff)
                buf=parts.setdefault(part,bytearray())
                for i,k in zip(tri.vertices,tri.loops):
                    n=(norm@m.corner_normals[k].vector).normalized()
                    x,y,z=n
                    normal=(basis@n) if hands else ((y,z,-x) if tag=='revolver' else (-y,z,x))
                    u,v=uv.data[k].uv if uv else (0,0)
                    buf.extend(struct.pack('<8fI',*pos[i],*normal,u,1-v,color))
    for k,data in parts.items():
        Path('assets',k+'.mesh').write_bytes(data)
        print(k,len(data)//108)
