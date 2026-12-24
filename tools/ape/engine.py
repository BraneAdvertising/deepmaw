"""The larger copy of one form for the engine version: godot/assets/kaiju/gormaul_f<form>.glb. Same bones, names and node layout as the web copy, more triangles and pixels.
APE_BIG=1 python mesh.py F m.pkl && python paint.py m.pkl out SIZE && APE_BIG=1 python engine.py out F X/kaiju/gormaul     (SIZE: 2048 for forms 2 and 3, 1024 for 0 and 1: occlusion, roughness and glow; colour and normal are painted here at twice that)
Then, from the repository: python tools/port/kaiju_maps.py X (takes the pictures out of the models), and the _hurt, _torn and _when files of X/kaiju/gormaul into godot/assets/kaiju/hide/."""
import sys, os, json, pickle, io, numpy as np
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import mesh, glb, paint
from PIL import Image
d, i, out = sys.argv[1], int(sys.argv[2]), sys.argv[3]; assert mesh.BUDGET is mesh.BIG, 'APE_BIG=1 is missing'
R = 1024 if i < 2 else 2048; stem = f'gormaul_f{i}'; UP = (.80, .92, 1.30, 1.38)[i]      # the young one is dark grey: the full lift made it beige in the sun
# the second skin, as tools/port/kaiju_maps.py makes it for the other monsters: wounded colour and relief; when (r wound order, g charge order, b charge light)
s2 = max(512, R // 2); small = {k: Image.open(f'{d}/{stem}_{k}.png').convert('RGB').resize((s2, s2), Image.BOX) for k in ('wounded_basecolor', 'wounded_normal', 'order', 'charge_emissive')}; small['wounded_basecolor'].point(lambda v: min(255, int(v * UP ** (1 / 2.2)))).save(f'{out}/{stem}_hurt.webp', quality=88); small['wounded_normal'].save(f'{out}/{stem}_torn.webp', quality=92); o = small['order'].split(); mk = np.asarray(o[2], float) / 255; op = Image.fromarray((mk * (.40 + .60 * np.asarray(o[0], float) / 255) * 255).astype(np.uint8)); Image.merge('RGB', (op, o[1], small['charge_emissive'].convert('L'))).save(f'{out}/{stem}_when.webp', quality=94)
if '--skins' in sys.argv: sys.exit()
M = pickle.load(open(f'{d}/m{i}.pkl', 'rb')); paint.LIFT = UP; C, N, A = paint.bands(M, 2 * R, 4 if i > 1 else 1); up = lambda x: np.clip(x * 255 + .5, 0, 255).astype(np.uint8)[::-1]
def webp(im, q): f = io.BytesIO(); im.save(f, 'WEBP', quality=q, method=5, exact=True); return f.getvalue()
C = np.clip(C, 0, .9)      # the web version lifts the coat in its shader (js/skinlight.js); here it is in the picture
maps = dict(basecolor=webp(Image.fromarray(np.concatenate([up(paint.SR(C)), up(A)[..., None]], -1)), 84), normal=webp(Image.fromarray(up(N * .5 + .5)), 86), **{k: webp(Image.open(f'{d}/{stem}_{k}.png'), 84) for k in ('orm', 'emissive')})
L = glb.join(glb.lods(M))
for n, l, m, r in L:      # a shape of its own keeps the trunk out of the mesh that holds the twenty shapes of the face (KaijuPack joins by shapes)
    if n == 'body_skin' and 'chg_4' in r['morph']: r['morph']['breathe'] = r['morph']['chg_4'] * .4
vs = np.concatenate([p['v'] for p in M['parts'] if p['mat'] == 'skin']); K = 2.3 / vs[:, 1].max(); clip = json.load(open(__file__.rsplit('/', 1)[0] + '/../../kaiju/manifest.json'))['characters']['gormaul']['forms'][i]['rom_test']
tri, _ = glb.write(M, L, maps, f'{out}/{stem}.glb', K, clip, cutoff=.5); print(stem, 'tris', tri, 'MB', round(os.path.getsize(f'{out}/{stem}.glb') / 1e6, 1), {k: len(v) // 1000 for k, v in maps.items()})
