#!/usr/bin/env python3
"""Fetches and prepares the surfaces of godot/speedtest (all CC0, listed in godot/LICENSES.md):  python3 -I tools/port/speedtest_assets.py
Needs Pillow and numpy. The results are in the repo; run it only to change them. Downloads go to ~/.dmport/dl/speedtest.
  facades_col / facades_nrm   10 photographed office fronts (ambientCG), one above the other: colour; normal x, normal y, roughness, (b) metal
  walls_col   / walls_nrm      6 plain walls for houses with drawn windows (Poly Haven)
  ground_col  / ground_nrm     6 grounds: asphalt, pavement, grass, sand, roof, rock
  sky.hdr                      a sky without a ground; leaves.png: twigs, drawn here"""
import io, json, math, os, random, urllib.request, zipfile
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot', 'speedtest', 'assets'); DL = os.path.expanduser('~/.dmport/dl/speedtest'); os.makedirs(DL, exist_ok=True); os.makedirs(OUT, exist_ok=True)
FACADES = ['Facade018A', 'Facade019A', 'Facade020A', 'Facade006', 'Facade021A', 'Facade022A', 'Facade023A', 'Facade024A', 'Facade025A', 'Facade005']
WALLS = ['brick_wall_006', 'dark_brick_wall', 'concrete_wall_008', 'painted_plaster_wall', 'white_sandstone_bricks_03', 'mixed_brick_wall']
GROUND = ['asphalt_02', 'concrete_pavement', 'leafy_grass', 'coast_sand_01', 'grey_roof_01', 'aerial_grass_rock']
SKY = 'kloofendal_48d_partly_cloudy_puresky'
def get(url, name):
    f = os.path.join(DL, name)
    if not os.path.exists(f) or os.path.getsize(f) == 0:
        r = urllib.request.Request(url, headers={'User-Agent': 'asset-fetch/1.0'}); d = urllib.request.urlopen(r, timeout=120).read(); open(f, 'wb').write(d)
    return f
def img(d, mode, s): return Image.open(io.BytesIO(d) if isinstance(d, bytes) else d).convert(mode).resize((s, s), Image.LANCZOS)
def pack(rows, name, s):
    n = len(rows); c = Image.new('RGB', (s, s * n)); m = Image.new('RGB', (s, s * n))
    for i, (col, nrm, rough, metal) in enumerate(rows):
        c.paste(col, (0, i * s)); r, g, _ = nrm.split(); m.paste(Image.merge('RGB', (r, g, rough)), (0, i * s))
    c.save(os.path.join(OUT, name + '_col.jpg'), quality=90); m.save(os.path.join(OUT, name + '_nrm.jpg'), quality=92, subsampling=0); print(name, n, 'layers')
def ambient(a, s):
    z = zipfile.ZipFile(get(f'https://ambientcg.com/get?file={a}_1K-JPG.zip', a + '.zip')); f = {n.split('_')[-1].split('.')[0]: n for n in z.namelist() if n.endswith('.jpg')}
    rd = lambda k, mode, d: img(z.read(f[k]), mode, s) if k in f else Image.new(mode, (s, s), d)
    return rd('Color', 'RGB', 128), rd('NormalGL', 'RGB', (128, 128, 255)), rd('Roughness', 'L', 200), None
def haven(a, s):
    j = json.load(open(get(f'https://api.polyhaven.com/files/{a}', a + '.json'))); pick = lambda *k: next(j[x]['1k']['jpg']['url'] for x in k if x in j)
    return tuple([img(get(pick('Diffuse', 'diff', 'Color'), a + '_c.jpg'), 'RGB', s), img(get(pick('nor_gl'), a + '_n.jpg'), 'RGB', s), img(get(pick('Rough', 'rough'), a + '_r.jpg'), 'L', s), None])
def leaves(s=512):
    """four twigs of leaves with a hard edge, on their own colour so that the edges do not turn black in the distance"""
    random.seed(4); im = Image.new('RGBA', (s * 2, s * 2), (62, 92, 34, 0)); d = ImageDraw.Draw(im)
    for q in range(4):
        ox, oy = (q % 2) * s + s / 2, (q // 2) * s + s / 2
        for k in range(210):
            a = random.random() * 6.283; r = (random.random() ** .6) * s * .43; x, y = ox + math.cos(a) * r, oy + math.sin(a) * r; b = a + random.uniform(-.9, .9); L = s * random.uniform(.045, .085); W = L * .42; ca, sa = math.cos(b), math.sin(b)
            v = random.uniform(.6, 1.25); c = (int(66 * v), int(98 * v), int(36 * v), 255); pts = [(-1, 0), (-.45, .8), (.2, .9), (1, 0), (.2, -.9), (-.45, -.8)]
            d.polygon([(x + (px * L * ca - py * W * sa), y + (px * L * sa + py * W * ca)) for px, py in pts], fill=c); d.line([(x - L * ca, y - L * sa), (x + L * ca, y + L * sa)], fill=(int(96 * v), int(126 * v), int(60 * v), 255), width=2)
    im.save(os.path.join(OUT, 'leaves.png'))
def sky(src, cap=40.0):
    """the picture with its sun cut to cap: the light of the sun comes from the engine's own sun, and a point 5000 times brighter than its surroundings turns into glitter in reflections"""
    d = open(src, 'rb').read(); i = d.index(b'\n\n') + 2; j = d.index(b'\n', i); r = d[i:j].split(); H, W = int(r[1]), int(r[3]); p = j + 1; o = np.zeros((H, W, 4), np.uint8); b = np.frombuffer(d, np.uint8)
    for y in range(H):
        p += 4
        for c in range(4):
            x = 0
            while x < W:
                n = int(b[p]); p += 1
                if n > 128: o[y, x:x + n - 128, c] = b[p]; p += 1; x += n - 128
                else: o[y, x:x + n, c] = b[p:p + n]; p += n; x += n
    f = o[..., :3] * np.exp2(o[..., 3:].astype(float) - 136); m = f.max(-1, keepdims=True); y, x = np.unravel_index(m[..., 0].argmax(), m.shape[:2]); f *= np.minimum(1, cap / np.maximum(m, 1e-6)); m = np.maximum(f.max(-1, keepdims=True), 1e-9); e = np.ceil(np.log2(m) + 1e-6)
    q = np.concatenate([np.clip(f / np.exp2(e) * 256, 0, 255), e + 128], -1).astype(np.uint8)
    with open(os.path.join(OUT, 'sky.hdr'), 'wb') as h:   # run-length form, as every reader expects it at this width
        h.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n' % (H, W))
        for y0 in range(H):
            h.write(bytes([2, 2, W >> 8, W & 255]))
            for c in range(4):
                row = q[y0, :, c].tobytes()
                for k in range(0, W, 128): t = row[k:k + 128]; h.write(bytes([len(t)]) + t)
    print('sky: sun at', round(x / W, 4), round(y / H, 4))
if __name__ == '__main__':
    pack([ambient(a, 1024) for a in FACADES], 'facades', 1024); pack([haven(a, 1024) for a in WALLS], 'walls', 1024); pack([haven(a, 1024) for a in GROUND], 'ground', 1024); leaves()
    j = json.load(open(get(f'https://api.polyhaven.com/files/{SKY}', SKY + '.json'))); sky(get(j['hdri']['2k']['hdr']['url'], SKY + '_2k.hdr'))
    import subprocess; print(subprocess.run(['ls', '-la', OUT], capture_output=True, text=True).stdout)
