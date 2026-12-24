#!/usr/bin/env python3
# Pictures of the monsters and of the sea animals in the form graphics cards read directly: a quarter of the video memory. Run by game.sh before the import, which then takes some minutes, once.
# Working copies keep the quick, rougher form that git has; game.sh puts these settings back at its end.
import glob, os, re, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot')); n = 0
for p in sorted(glob.glob('assets/kaiju/hide/*.webp.import') + [q for e in ('jpg', 'png', 'webp') for q in glob.glob(f'assets/sea_life/*.{e}.import')]):
    s = open(p).read(); normal, glow = '_relief' in p or '_torn' in p or '_normal' in p, '_light' in p
    t = re.sub(r'compress/mode=\d', 'compress/mode=2', s)
    t = re.sub(r'compress/high_quality=\w+', 'compress/high_quality=' + ('false' if normal or glow else 'true'), t)
    t = re.sub(r'compress/normal_map=\d', 'compress/normal_map=' + ('1' if normal else '2'), t)
    if 'gormaul' in p and '_skin' in p: t = re.sub(r'mipmaps/alpha_test_threshold=.*', 'mipmaps/alpha_test_threshold=0.42', t.replace('mipmaps/preserve_alpha_test_coverage=false', 'mipmaps/preserve_alpha_test_coverage=true'))   # its hair is cut out of the picture at 0.42 (KaijuModel.Plain): without this it gets bald with distance
    if t != s: open(p, 'w').write(t); n += 1
print(f'{n} pictures to be packed for the card')
sys.exit(0)
