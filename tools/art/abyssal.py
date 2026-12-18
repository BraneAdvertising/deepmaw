"""Build the beta skin from art/Abyssal.blend with Blender 4.5 in background mode.
Run from the repository root. The source scene is never saved.
"""
import json
from pathlib import Path
import struct

import bpy
import numpy as np

# Coordinates in the sculpt are nose, left, up. Game space is left, up, nose.
def game(p):
    return ((np.asarray(p) - [3.28, 0, 0])[..., [1, 2, 0]] * .273).astype('<f4')

nodes, joints, bind = [], {}, []
def bone(name, parent, pos):
    v = game(pos)
    local = v.copy()
    if parent:
        index = joints[parent]
        local -= bind[index]
        nodes[index].setdefault('children', []).append(len(nodes))
    joints[name] = len(nodes)
    nodes.append(dict(name=name, translation=local.tolist()))
    bind.append(v)

bone('hips', None, (.4, 0, 4.2))
bone('chest', 'hips', (4.86, 0, 4.68))
bone('neck', 'chest', (6.14, 0, 4.8))
bone('head', 'neck', (7.75, 0, 5.1))
bone('jaw', 'head', (8.291, 0, 5.212))
bone('anchor_mouth', 'head', (10.24, 0, 4.77))
bone('anchor_chest', 'chest', (5.52, 0, 4.1))
for side, sign in [('R',-1), ('L',1)]:
    bone('arm_'+side, 'chest', (5.28, sign*1.76, 5.01))
    bone('elbow_'+side, 'arm_'+side, (4.94, sign*2.3, 3.29))
    bone('hand_'+side, 'elbow_'+side, (5.84, sign*2.57, 1.06))
    bone('thigh_'+side, 'hips', (.36, sign*1.67, 4.25))
    bone('shin_'+side, 'thigh_'+side, (.75, sign*1.89, 2.99))
    bone('foot_'+side, 'shin_'+side, (-1.13, sign*2.18, 1.06))
tail = [(-.61,0,4.04),(-1.64,.1,3.8),(-2.7,.25,3.56),(-3.8,.37,3.38),
        (-4.87,.45,3.32),(-5.94,.47,3.4),(-7,.39,3.56),(-8,.29,3.6),
        (-9,.14,3.52),(-9.96,.04,3.24)]
for i, pos in enumerate(tail):
    bone(f'tail_{i}', f'tail_{i-1}' if i else 'hips', pos)

def weights(obj, points):
    """Blend at anatomical joints. Keep teeth, feet and dorsal blades rigid."""
    name = obj.name
    x,y,z = points.T.astype(float)
    side = 'R' if y.mean() < 0 else 'L'
    group = obj.users_collection[0].name[:2]
    if group == '05':
        chain = [('jaw' if obj.parent.name == 'Jaw pivot' else 'head', 0)]
    elif group == '02' or name.startswith(('Ulna blade','Lateral barb','Wrist guard')):
        if name.startswith('Hind limb'):
            chain = [('foot_'+side, .79), ('shin_'+side, 1.42), ('shin_'+side, 2.57), ('thigh_'+side, 3.39)]
        elif name.startswith('Hind'):
            chain = [('foot_'+side, 0)]
        elif name.startswith(('Carpus','Splayed digit','Talons')):
            chain = [('hand_'+side, 0)]
        elif name.startswith(('Ulna blade','Lateral barb')):
            chain = [('elbow_'+side, 0)]
        elif name.startswith(('Heavy forearm','Wrist guard')):
            chain = [('hand_'+side, .79), ('elbow_'+side, 1.47), ('elbow_'+side, 3.16), ('arm_'+side, 3.96)]
        else:
            chain = [('elbow_'+side, 2.82), ('arm_'+side, 3.59)]
        x = z
    else:
        chain = [(f'tail_{i}', t[0]) for i,t in reversed(list(enumerate(tail)))]
        chain += [('hips', .53), ('chest', 4.94), ('neck', 6.65), ('head', 7.98)]
        if name.startswith('Recurved dorsal'):
            x = np.full_like(x, x[z < np.quantile(z,.18)].mean())
    ids, knots = zip(*chain)
    indices = np.array([joints[i] for i in ids])
    idx = np.interp(x, knots, np.arange(len(knots)))
    lo = idx.astype(int)
    js = np.zeros((len(x),4), np.uint8)
    ws = np.zeros_like(js)
    js[:,0] = indices[lo]
    js[:,1] = indices[np.ceil(idx).astype(int)]
    ws[:,1] = np.rint(255*(idx-lo))
    ws[:,0] = 255-ws[:,1]
    return js,ws

# Bake the sculpt's per-vertex relief and a cool mineral palette in linear color.
palette = np.array([[15,18,21],[24,28,32],[34,37,42],[53,52,51],[158,139,108],
                    [9,4,5],[3,5,7],[1,22,27],[1,43,50],[66,66,66],[20,6,8],[8,26,30],[1,26,30]])
def primitive(obj, mesh):
    n = len(mesh.vertices)
    p = np.empty(n*3,'f')
    normal = np.empty_like(p)
    mesh.vertices.foreach_get('co',p)
    mesh.vertices.foreach_get('normal',normal)
    p = p.reshape(-1,3) + np.array(obj.matrix_world.translation)
    normal = normal.reshape(-1,3)[:,[1,2,0]]
    js,ws = weights(obj,p)
    tint = np.ones(n,'f')
    if mesh.attributes.get('Relief'):
        mesh.attributes['Relief'].data.foreach_get('value',tint)
    x,y,z = p.T
    tint = (.17+.87*tint)*(.81+.19*normal[:,1]+.143*np.sin(9*x+5*y)*np.cos(11*z-4*y))
    mat = int(obj.active_material.name[:2])-1
    color = np.clip(tint[:,None]*palette[mat],0,255).astype('B')
    mesh.calc_loop_triangles()
    tri = np.empty(len(mesh.loop_triangles)*3,'i')
    mesh.loop_triangles.foreach_get('vertices',tri)
    # Bind-space wave timing, backlit blade tips, fissures and oral glow.
    # Pack as normalized bytes so the same shader works at every resolution.
    pulse = np.zeros((n,4),'f')
    pulse[:,0] = np.clip((x+10.7)/21.2,0,1)
    if obj.name.startswith(('Recurved dorsal','Caudal thorn','Serrated ridge')):
        pulse[:,1] = np.clip((z-z.min())/max(.01,np.ptp(z)),0,1)**1.24
        pulse[:,2] = 1
    elif mat < 4:
        pulse[:,2] = .42 if obj.users_collection[0].name[:2] != '05' else .16
    elif mat in (5,10,11,12):
        pulse[:,3] = 1
    return (game(p),normal,color,js,ws,np.rint(pulse*255).astype('B'),tri)

# Write a single buffer with one shared skeleton and just two draws per level.
buf = bytearray()
views, accessors, meshes = [], [], []
def accessor(a, normalized=False):
    while len(buf)%4:
        buf.append(0)
    views.append(dict(buffer=0, byteOffset=len(buf), byteLength=a.nbytes))
    buf.extend(a.tobytes())
    ac = dict(bufferView=len(views)-1, componentType={'f':5126,'B':5121,'H':5123}[a.dtype.char],
              count=len(a), type={1:'SCALAR',3:'VEC3',4:'VEC4',16:'MAT4'}[a.shape[-1] if a.ndim>1 else 1])
    if normalized:
        ac['normalized'] = True
    if ac['type']=='VEC3' and a.dtype.char=='f':
        ac.update(min=a.min(0).tolist(),max=a.max(0).tolist())
    accessors.append(ac)
    return len(accessors)-1

inverse = np.tile(np.eye(4,dtype='f'),(len(bind),1,1))
inverse[:,3,:3] = -np.asarray(bind)
skin = dict(joints=list(range(len(bind))), skeleton=0, inverseBindMatrices=accessor(inverse.reshape(-1,16)))
mats = [dict(name='Basalt',pbrMetallicRoughness=dict(metallicFactor=.32,roughnessFactor=.51)),
        dict(name='Luminous',emissiveFactor=[0,.78,1],pbrMetallicRoughness=dict(metallicFactor=0,roughnessFactor=.35))]
parts = [o for o in bpy.context.scene.objects if o.type=='MESH' and o.name!='Stage']
mods = {o:o.modifiers.new('Game detail','DECIMATE') for o in parts}
for level, ratio in enumerate([.025,.008,.0026]):
    active = []
    for o,mod in mods.items():
        n = len(o.data.vertices)
        if level==1 and n<550 and not o.name.startswith(('Luminous iris','Tail photophore','Gill slit','Rib vent','Upper fang','Lower fang')):
            continue
        if level==2 and not (n>=6500 or o.name.startswith(('Recurved dorsal','Crown core','Scapular boss','Splayed digit','Hind digit','Luminous iris','Rib vent','Mandibular arch','Cranial vault','Carpus','Pointed chin'))):
            continue
        active.append(o)
        budget = max([10,6,4][level], n*ratio)
        if o.name.startswith(('Luminous iris','Gill slit','Tail photophore','Rib vent')):
            budget = [38,20,10][level]
        mod.ratio = min(1,budget/n)
        mod.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    groups = [[],[]]
    for o in active:
        m = o.evaluated_get(dg).data
        if len(m.polygons):
            groups[int(o.active_material.name[:2]) in (8,9,13)].append(primitive(o,m))
    primitives = []
    for material,group in enumerate(groups):
        attr = {}
        for i,key in enumerate(['POSITION','NORMAL','COLOR_0','JOINTS_0','WEIGHTS_0','_PULSE']):
            a = np.concatenate([g[i] for g in group])
            if key=='COLOR_0':
                a = np.column_stack([a,np.full(len(a),255,'B')])
            attr[key] = accessor(a,key in ('COLOR_0','WEIGHTS_0','_PULSE'))
        offsets = np.cumsum([0]+[len(g[0]) for g in group])
        assert offsets[-1]<65535
        indices = np.concatenate([g[-1]+k for g,k in zip(group,offsets)])
        primitives.append(dict(attributes=attr, indices=accessor(indices.astype('<u2')),material=material))
        print('LOD',level,material,offsets[-1],'vertices',len(indices)//3,'triangles',flush=True)
    nodes.append(dict(name='Abyssal_LOD'+str(level),mesh=len(meshes),skin=0))
    meshes.append(dict(primitives=primitives))

doc = dict(asset=dict(version='2.0'),scenes=[dict(nodes=[0,*range(len(bind),len(nodes))])],
           scene=0,nodes=nodes,skins=[skin],meshes=meshes,materials=mats,
           buffers=[dict(byteLength=len(buf))],bufferViews=views,accessors=accessors)
def chunk(data,tag,fill):
    data += fill*((-len(data))%4)
    return struct.pack('<I4s',len(data),tag)+data
data = chunk(json.dumps(doc,separators=(',',':')).encode(),b'JSON',b' ') + chunk(buf,b'BIN\0',b'\0')
Path('kaiju/abyssal/abyssal.glb').write_bytes(struct.pack('<4sII',b'glTF',2,12+len(data))+data)
