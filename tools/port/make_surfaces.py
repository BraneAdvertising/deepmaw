"""The photographed surfaces for things from recipes: python3 tools/port/make_surfaces.py <folder with the pictures>   writes godot/assets/make/stuff_col.webp and stuff_nrm.webp, six layers of 512 (2 by 3).
From polyhaven.com (CC0), 1k JPEG, named <name>_d.jpg, _n.jpg (normal, GL), _r.jpg (roughness). The colours are divided by their own mean, so that a layer only brings grain and every part keeps the colour of its recipe. Needs Pillow and numpy."""
import os, sys
import numpy as np
from PIL import Image
LAYERS = ['coated_pine', 'rough_linen', 'brushed_concrete', 'rust_coarse_01', 'brown_leather', 'fine_grained_wood']; TURN = {'fine_grained_wood'}   # grain along the picture's width
src, out = sys.argv[1], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot', 'assets', 'make'); S = 512; col = np.zeros((3 * S, 2 * S, 3), np.uint8); nrm = np.zeros_like(col)
for i, n in enumerate(LAYERS):
    f = lambda k: np.asarray(Image.open(f'{src}/{n}_{k}.jpg').convert('RGB').resize((S, S), Image.LANCZOS), np.float32) / 255
    d, m, r = f('d'), f('n'), f('r')[..., :1]
    if n in TURN: d, r, m = np.rot90(d), np.rot90(r), np.rot90(m); m = np.stack([m[..., 1], 1 - m[..., 0], m[..., 2]], -1)
    lin = d ** 2.2; lin = lin / lin.mean((0, 1)) * 0.214   # mean 0.5 in the picture
    y, x = i // 2 * S, i % 2 * S; col[y:y + S, x:x + S] = np.clip(lin, 0, 1) ** (1 / 2.2) * 255; nrm[y:y + S, x:x + S] = np.concatenate([m[..., :2], r], -1) * 255
os.makedirs(out, exist_ok=True); Image.fromarray(col).save(out + '/stuff_col.webp', quality=88, method=6); Image.fromarray(nrm).save(out + '/stuff_nrm.webp', quality=90, method=6); print('done', [os.path.getsize(out + f'/stuff_{k}.webp') for k in ('col', 'nrm')])
