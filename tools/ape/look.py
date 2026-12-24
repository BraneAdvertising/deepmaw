"""The game mesh with its own maps, rendered: python look.py <dir with m<form>.pkl and maps> <form> <out prefix> [size] [views]"""
import sys, pickle, numpy as np, bpy, math
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import clay
def material(name, d, stem, cut, st=''):
    M = bpy.data.materials.new(name); M.use_nodes = True; T = M.node_tree; b = T.nodes['Principled BSDF']; tex = {}
    def im(k, srgb): n = T.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{d}/{stem}_{k}.png', check_existing=True); n.image.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; n.image.alpha_mode = 'CHANNEL_PACKED'; return n
    c = im(st + 'basecolor', 1); o = im(st + 'orm', 0); s = T.nodes.new('ShaderNodeSeparateColor'); T.links.new(o.outputs[0], s.inputs[0]); mu = T.nodes.new('ShaderNodeMix'); mu.data_type = 'RGBA'; mu.blend_type = 'MULTIPLY'; mu.inputs[0].default_value = .7; T.links.new(c.outputs[0], mu.inputs[6]); T.links.new(s.outputs[0], mu.inputs[7]); T.links.new(mu.outputs[2], b.inputs['Base Color']); T.links.new(s.outputs[1], b.inputs['Roughness'])
    n = im(st + 'normal', 0); nm = T.nodes.new('ShaderNodeNormalMap'); nm.uv_map = 'uv'; T.links.new(n.outputs[0], nm.inputs[1]); T.links.new(nm.outputs[0], b.inputs['Normal']); e = im(st + 'emissive', 1); T.links.new(e.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2.2
    if cut: g = T.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .45; T.links.new(c.outputs[1], g.inputs[0]); T.links.new(g.outputs[0], b.inputs['Alpha'])
    return M
POSES = dict(wide=dict(jaw=(62, 0, 0), head=(-14, 0, 0)), open=dict(jaw=(20, 0, 0), x_thumb_L=(0, 0, -25), x_finger_1_L=(-55, 0, 0), x_finger_2_L=(-55, 0, 0), x_finger_1_R=(-70, 0, 0), x_finger_2_R=(-70, 0, 0)), roar=dict(jaw=(38, 0, 0), head=(-14, 0, 0), neck_1=(-8, 0, 0)), rest={}, arm=dict(upperarm_L=(-70, 0, 35), upperarm_R=(30, 0, -20), forearm_L=(-40, 0, 0), head=(0, 25, 0), jaw=(20, 0, 0), thigh_L=(-40, 0, 0), shin_L=(35, 0, 0)))
def posed(M, p, r, S, mo={}):
    v, n = r['v'], r['n']; src = r.get('src', np.arange(len(v)))
    for k, x in mo.items():
        if k in p.get('morph', {}): v = v + p['morph'][k][src] * x
    A = (S[p['ji'][src]] * p['jw'][src][..., None, None]).sum(1); w = np.einsum('nij,nj->ni', A[:, :3, :3], v) + A[:, :3, 3]; m = np.einsum('nij,nj->ni', A[:, :3, :3], n); return dict(r, v=w, n=m / (np.linalg.norm(m, axis=1, keepdims=True) + 1e-9))
def put(name, r, mat):
    o = clay.obj(name, r['v'], r['f']); m = o.data; m.materials.clear(); m.materials.append(mat); m.uv_layers.new(name='uv').data.foreach_set('uv', r['uv'][r['f']].astype(np.float32).ravel()); n = r['n']; m.normals_split_custom_set_from_vertices(np.stack([n[:, 0], -n[:, 2], n[:, 1]], 1).tolist()); return o
if __name__ == '__main__':
    d, i, out = sys.argv[1], int(sys.argv[2]), sys.argv[3]; size = int(sys.argv[4]) if len(sys.argv) > 4 else 600; want = sys.argv[5].split(',') if len(sys.argv) > 5 else ['three', 'front', 'face', 'side', 'back']; M = pickle.load(open(f'{d}/m{i}.pkl', 'rb')); bpy.ops.wm.read_factory_settings(use_empty=True); J = M['J']; A, B = (material(n, d, f'gormaul_f{i}', c, 'wounded_' if 'wounded' in sys.argv else '') for n, c in (('all', 0), ('fur', 1)))
    import rig; pn = sys.argv[6] if len(sys.argv) > 6 else 'roar'; S = rig.pose(*M['bones'], POSES[pn]); mo = dict(snarl_L=.8, snarl_R=.8, brow_angry=.9, jaw_open_fix=.5, nostril_flare=.6, lip_lower_down=.4) if pn != 'rest' else {}
    for p in M['parts']:
        if '_broken' not in p['name']: put(p['name'], posed(M, p, p['rv'], S, mo), A)
    q = M['fur']; import mesh; H = 1 - mesh.FUR_V; uv = q['vuv'].copy(); uv[:, 1] = H + uv[:, 1] * mesh.FUR_V * .995 + .0004; put('fur', posed(M, q, dict(v=q['v'], f=q['f'], n=q['n'], uv=uv), S), B); clay.stage((size, size), 24); hy, hz = J['head'][1], J['head'][2]
    s = bpy.context.scene; s.cycles.transparent_max_bounces = 24; V_ = dict(hand=(20, 10, 2.2, (J['claws_L'][0], -J['claws_L'][2], .30)), belly=(20, 0, 3.2, (0, -.4, J['chest'][1] - .1)), headf=(0, 0, 2.6, (0, -(hz + .18), hy + .06)), nape=(150, 25, 2.6, (0, -(hz - .2), hy + .05)), three=(38,), front=(0,), side=(90,), back=(205,), face=(28, 2, 2.6, (0, -(hz + .18), hy + .06)))
    for v in want: clay.shot(f'{out}_{v}.png', *V_[v])
