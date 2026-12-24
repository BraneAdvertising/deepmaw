#!/usr/bin/env python3
"""Import settings for assets/sea_life. Godot takes the pictures out of a .glb uncompressed (four times the video memory) and works out levels of detail that we already have.
Run after a first `$GODOT --headless --path godot --import`, then import once more. Only the .glb.import files are committed; the pictures get theirs in tools/port/textures.py when the game is built."""
import glob, os, re
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../godot/assets/sea_life'); n = 0
have = {os.path.basename(f)[:-4] for f in glob.glob(D + '/*.glb')}
for f in glob.glob(D + '/*.import'):
    if not os.path.exists(f[:-7]): os.remove(f); continue
    s = t = open(f).read()
    if '.glb' in f: t = re.sub(r'meshes/generate_lods=\w+', 'meshes/generate_lods=false', t)
    else:
        t = re.sub(r'compress/mode=\d', 'compress/mode=2', t); t = re.sub(r'compress/high_quality=\w+', 'compress/high_quality=%s' % ('true' if '_color' in f else 'false'), t); t = re.sub(r'compress/normal_map=\d', 'compress/normal_map=%d' % (1 if '_normal' in f else 2), t); t = re.sub(r'detect_3d/compress_to=\d', 'detect_3d/compress_to=0', t)
    if t != s: open(f, 'w').write(t); n += 1
print(n, 'files changed')
