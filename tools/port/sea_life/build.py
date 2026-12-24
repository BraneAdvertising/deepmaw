#!/usr/bin/env python3
"""Builds godot/assets/sea_life/<name>.glb out of the sources in sources.json (get them with fetch.py first).
    python -I build.py [name ...]      python = one with bpy 5.3.1, numpy, scipy, pillow; SEA_CACHE as in fetch.py; SEA_OUT another target folder; SEA_THREADS"""
import sys; sys.dont_write_bytecode = True
import json, os, sys, time, traceback
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
import sealib as S
from recipes import R
CACHE = os.environ.get('SEA_CACHE') or os.path.expanduser('~/.dmport/sea_src'); OUT = os.environ.get('SEA_OUT') or os.path.join(HERE, '../../../godot/assets/sea_life'); TH = int(os.environ.get('SEA_THREADS', 3))


def build(name):
    r = dict(R[name]); t0 = time.time(); S.reset(TH); L = r['L']
    if r.get('make'):
        objs, arm, size = r['make'](S, name, L); return finish(name, objs, arm, size, t0)
    if r.get('mold'): hi = r['mold'](S, L)
    else: src = r.get('src', name); hi = S.load(os.path.join(CACHE, src + '.glb'), r.get('skip', ()), r.get('frame'))
    if not r.get('mold'): S.clean(hi, r.get('parts', .01), r.get('weld', 2e-5)); S.cut(hi, r.get('fine', 260000)); S.place(hi, r.get('nose', '-X'), r.get('up', '+Z'), L, r.get('rot', (0, 0, 0)), r.get('straight', 0), r.get('span'), r.get('straight_z', 0))
    if r.get('sub'): S.subdivide(hi, r['sub'])
    if r.get('drop'): S.delete(hi, r['drop'](S.co(hi.data) / L))
    if r.get('shape'): S.put(hi.data, r['shape'](S.co(hi.data), L))
    if r.get('add'): hi = S.join([hi] + r['add'](S, L))
    if r.get('thicket'): hi = S.thicket(hi, L, **r['thicket'])
    if r.get('flat'): S.lay_flat(hi, L)
    if r.get('base') is not None: S.base(hi, r['base'])
    S.smooth(hi); S.say('loaded', S.tris(hi), 'triangles', round(time.time() - t0), 's'); lod = r.get('lod', (9000, 2600, 500)); size = r.get('tex', 1024); ext = L * r.get('ext', .006)
    if r.get('keep'):
        S.keep_skins(hi, name, r.get('look', []), L, size, *r['keep'], rough=r.get('rough', .12), glow=r.get('glow')); objs = [S.cut(S.dup(hi, name + '_LOD0'), lod[0])]
        for i, k in enumerate(lod[1:]): objs.append(S.cut(S.fewer(S.dup(objs[0], '%s_LOD%d' % (name, i + 1)), r.get('few', (1, 1))[i]), k))
        import bpy; bpy.data.objects.remove(hi); return finish(name, objs, r['rig'](S, objs, L), size, t0)
    lo = S.dup(hi, name + '_LOD0')
    if r.get('remesh'): S.remesh(lo, L * r['remesh'])
    S.cut(lo, lod[0]); skin(S, r, lo, hi, name, size, ext, L); S.say('pictures taken', round(time.time() - t0), 's'); objs = [lo]
    for i, k in enumerate(lod[1:]):
        n = '%s_LOD%d' % (name, i + 1); o = S.cut(S.dup(objs[-1], n), k)
        if S.tris(o) > k * 1.35:          # the seams of the UV hold it up: a skin of its own, with smaller pictures
            import bpy; bpy.data.objects.remove(o); o = S.dup(lo, n); o.data.uv_layers.remove(o.data.uv_layers[0]); S.cut(o, k)
            if S.tris(o) > k * 1.35: bpy.data.objects.remove(o); o = S.dup(hi, n); S.remesh(o, L * r.get('grain', .006)); S.cut(o, k)
            skin(S, r, o, hi, n, size >> (i + 1), ext * (1.6 + i), L)
        S.smooth(o); objs.append(o)
    import bpy; bpy.data.objects.remove(hi); arm = r['rig'](S, objs, L) if r.get('rig') else None; finish(name, objs, arm, size, t0)


def skin(S, r, lo, hi, name, size, ext, L):
    """New UV and pictures for `lo`, taken from the fine model `hi`."""
    name = name.replace('_LOD0', ''); S.smooth(lo); S.unwrap(lo, r.get('angle', 66)); a = lambda k, **kw: S.bake(lo, hi, size, k, ext, **kw)
    col = a('color')[..., :3]; nor = a('normal', samples=4)[..., :3]; pos = a('pos')[..., :3]; d = a('dir')[..., :3]; al = a('alpha')[..., :1] if r.get('alpha') else None
    miss = (nor.sum(-1) < .05) | ((col.sum(-1) <= 1e-6) & (r.get('holes', 1) > 0)); col, nor = S.fill(col, miss), S.fill(nor, nor.sum(-1) < .05)
    col = S.alive(np.clip(col, 0, None), pos, d, L, r.get('look', []))
    if r.get('fins'):          # a scan is lit from the front only, so clear fins come out black: give them light
        S.thickness(lo, L); th = a('thin')[..., :1]; lo.data.color_attributes.remove(lo.data.color_attributes['thin']); f = r['fins']; l = (col * (.25, .65, .1)).sum(-1, keepdims=True); m = float(np.median(l[th > .6])) if (th > .6).any() else .1; w = th * f[3]; col = col * (1 - w) + (col * .5 + S.linear(np.array(f[:3])) * (.45 + .55 * np.clip(l / max(m, 1e-3), 0, 2.5))) * w
    if r.get('paint'): col = r['paint'](col, pos, d, L, S)
    if r.get('fade') and al is not None: al = r['fade'](al, pos, d, L, S)
    if r.get('ao'): col = col * (1 - r['ao'] * (1 - a('ao', samples=24)[..., :1]))
    c = S.srgb(col); im = S.image(name + '_color', np.concatenate([c, al], -1) if al is not None else c, alpha=al is not None, q=88); n = S.image(name + '_normal', nor, data=True, q=86)
    lo.data.materials.append(S.material(name, im, n, r.get('rough', .42), alpha=(r['alpha'] if al is not None else False), double=r.get('double', al is not None), emit=r.get('glow'), spec=r.get('spec', .5)))


def finish(name, objs, arm, size, t0):
    f = os.path.join(OUT, name + '.glb'); S.export(f, arm, objs, 'AUTO'); print('%s: %s triangles, %d px, %.2f MB, %d s' % (name, ' / '.join(str(S.tris(o)) for o in objs), size, os.path.getsize(f) / 1e6, time.time() - t0), flush=True)


if __name__ == '__main__':
    for n in sys.argv[1:] or list(R):
        print('==', n, flush=True)
        try: build(n)
        except Exception: traceback.print_exc()
