#!/usr/bin/env python3
# Takes the pictures out of the sea animals' .glb files before Godot imports them: python3 -I tools/port/pictures.py   (a second or two; does nothing where they are there already)
# Godot would do it itself, but git has the .import files of these pictures (they say how to compress them) and a checksum in them tells Godot that it was done long ago. On a fresh copy it then puts every picture
# into the model uncompressed: 536 MB instead of what the lines below print. Run by game.sh only: importing them in their fine form takes ten minutes, once, and a working copy can do without.
import glob, json, os, struct
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot')); new = 0
for g in sorted(glob.glob('assets/sea_life/*.glb')):
    b = open(g, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); body = 20 + n + 8; wrote = False
    for i, im in enumerate(j.get('images', [])):
        if 'bufferView' not in im: continue
        v = j['bufferViews'][im['bufferView']]; at = body + v.get('byteOffset', 0); end = {'image/jpeg': '.jpg', 'image/png': '.png', 'image/webp': '.webp'}[im['mimeType']]
        f = f"{g[:-4]}_{im.get('name') or i}{end}"
        if not os.path.exists(f + '.import'): print('no .import for', f); continue
        if not os.path.exists(f): open(f, 'wb').write(b[at:at + v['byteLength']]); new += 1; wrote = True
    if wrote:   # a model that was imported without its pictures is imported again: Godot looks at this file's checksum
        for m in glob.glob('.godot/imported/' + os.path.basename(g) + '-*.md5'): os.remove(m)
if new: print(new, 'pictures taken out of the sea animals')
