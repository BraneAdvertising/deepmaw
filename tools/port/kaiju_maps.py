#!/usr/bin/env python3
"""The second skin of the monsters for the Godot build: python3 tools/port/kaiju_maps.py
kaiju/<species>/<form>_maps.webp holds six pictures one after another (wounded colour, relief, orm, light; charge light; order: r when a place is wounded, g when it lights up).
Out come three per form at half size: _hurt (colour), _torn (relief), _when (r wound order, g charge order, b charge light)."""
import glob, io, os, struct
from PIL import Image
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'))
for f in sorted(glob.glob('kaiju/*/*_f[0-3]_maps.webp')):
    if 'gormaul' in f: continue      # its engine model is a larger one with an atlas of its own: tools/ape/engine.py makes these three
    b, at, pics = open(f, 'rb').read(), 0, []
    while at + 12 <= len(b) and b[at:at + 4] == b'RIFF': n = 8 + struct.unpack('<I', b[at + 4:at + 8])[0]; pics.append(Image.open(io.BytesIO(b[at:at + n])).convert('RGB')); at += n + (n & 1)
    assert len(pics) == 6, f; size = max(512, pics[0].width // 2); small = [p.resize((size, size), Image.BOX) for p in pics]; out = 'godot/assets/kaiju/' + os.path.basename(f)[:-10]
    small[0].save(out + '_hurt.webp', quality=88); small[1].save(out + '_torn.webp', quality=92); o = small[5].split(); Image.merge('RGB', (o[0], o[1], small[4].convert('L'))).save(out + '_when.webp', quality=94); print(out, size)
