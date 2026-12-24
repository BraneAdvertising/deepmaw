#!/usr/bin/env python3
"""The surfaces of the town, 2048 points a layer:  python3 -I tools/port/town_assets.py
The same free pictures (CC0, godot/LICENSES.md) as tools/port/speedtest_assets.py, larger. Compared in the game at 2560 x 1440 with the lens as low as it goes (R 0.4): 2048 is clearly sharper than 1024, 4096 looks the same as 2048 and costs four times the memory.
Each file holds its layers two side by side (WebP ends at 16383 points): slices/horizontal=2 in the .import files. Needs Pillow; the results are in the repo, downloads go to ~/.dmport/dl/town."""
import importlib.util, io, json, os, zipfile
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); q = importlib.util.spec_from_file_location('a', os.path.join(here, 'speedtest_assets.py')); A = importlib.util.module_from_spec(q); q.loader.exec_module(A)
A.DL = os.path.expanduser('~/.dmport/dl/town'); os.makedirs(A.DL, exist_ok=True); OUT = os.path.join(here, '..', '..', 'godot', 'assets', 'town'); S = 2048
def ambient(a):
    z = zipfile.ZipFile(A.get(f'https://ambientcg.com/get?file={a}_2K-JPG.zip', a + '_2K.zip')); f = {n.split('_')[-1].split('.')[0]: n for n in z.namelist() if n.endswith('.jpg')}
    g = lambda k, mode, d: A.img(z.read(f[k]), mode, S) if k in f else Image.new(mode, (S, S), d)
    return g('Color', 'RGB', 128), g('NormalGL', 'RGB', (128, 128, 255)), g('Roughness', 'L', 200)
def haven(a):
    j = json.load(open(A.get(f'https://api.polyhaven.com/files/{a}', a + '.json'))); p = lambda *k: next(j[x]['2k']['jpg']['url'] for x in k if x in j)
    return A.img(A.get(p('Diffuse', 'diff', 'Color'), a + '_c2.jpg'), 'RGB', S), A.img(A.get(p('nor_gl'), a + '_n2.jpg'), 'RGB', S), A.img(A.get(p('Rough', 'rough'), a + '_r2.jpg'), 'L', S)
def pack(rows, name):
    h = (len(rows) + 1) // 2; c = Image.new('RGB', (2 * S, h * S)); m = Image.new('RGB', (2 * S, h * S))
    for i, (col, nrm, rough) in enumerate(rows): at = (i % 2 * S, i // 2 * S); c.paste(col, at); r, g, _ = nrm.split(); m.paste(Image.merge('RGB', (r, g, rough)), at)
    c.save(os.path.join(OUT, name + '_col.webp'), quality=88, method=4); m.save(os.path.join(OUT, name + '_nrm.webp'), quality=90, method=4); print(name, len(rows))
if __name__ == '__main__':
    pack([haven(a) for a in A.GROUND], 'ground'); pack([haven(a) for a in A.WALLS], 'walls'); pack([ambient(a) for a in A.FACADES], 'facades')
