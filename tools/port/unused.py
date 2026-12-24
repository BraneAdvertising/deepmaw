#!/usr/bin/env python3
# What the game never loads stays out of the package: python3 -I tools/port/unused.py   writes it into exclude_filter of export_presets.cfg; game.sh runs it and puts the file back afterwards.
#   - sea animals whose name stands in no program text outside the demos (a model is loaded by its name in quotes: SeaAnimal.Scene, SeaCast.Sorts), with their pictures
#   - the monsters' .glb files: slim.py puts them in as plain files, not as imported scenes (Prepared.cs)
#   - files in assets and ui that git does not know
#   - pictures of ui/demo that only the demo of the interface shows
import glob, os, re, subprocess
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot'))
text = ''.join(open(f, errors='ignore').read() for d in ('game', 'core') for e in ('cs', 'tscn', 'tres', 'json') for f in glob.glob(f'{d}/**/*.{e}', recursive=True) if 'Demo' not in os.path.basename(f) and '/obj/' not in f and '/bin/' not in f)
out = ['assets/kaiju/*_f?.glb']; names = [os.path.basename(g)[:-4] for g in sorted(glob.glob('assets/sea_life/*.glb'))]; used = [n for n in names if f'"{n}"' in text]
for n in names:
    if n in used: continue
    out.append(f'assets/sea_life/{n}.glb')
    # a picture belongs to the model with the longest name that fits: coral_star_... is not coral's
    out += [p for p in sorted(glob.glob(f'assets/sea_life/{n}_*')) if p.endswith(('.jpg', '.png', '.webp')) and max((m for m in names if os.path.basename(p).startswith(m + '_')), key=len) == n]
# pictures whose model is gone altogether (two jellies: 9 MB of the package)
lone = [p for p in sorted(glob.glob('assets/sea_life/*')) if p.endswith(('.jpg', '.png', '.webp')) and not any(os.path.basename(p).startswith(m + '_') for m in names) and os.path.basename(p) not in text]; out += lone
out += [p for p in sorted(glob.glob('ui/demo/*.jpg')) if os.path.basename(p)[:-4] not in re.findall(r'ui/demo/(\w+)', text) and f'"{os.path.basename(p)[:-4]}"' not in text]
# what git does not know: pictures that an older version took out of a model stay behind in a working copy and would all be packed (they made 550 MB of 226, twice)
stray = [f for f in subprocess.run(['git', 'ls-files', '--others', 'assets', 'ui'], capture_output=True, text=True).stdout.split('\n') if f and not f.endswith('.import') and not f.endswith('.uid')]; out += stray
s = open('export_presets.cfg').read(); assert 'sea_life' not in s, 'export_presets.cfg already has a list of an earlier build in it: git checkout godot/export_presets.cfg'
s = re.sub(r'(exclude_filter="[^"]*)"', lambda m: m[1] + ',' + ','.join(out) + '"', s); open('export_presets.cfg', 'w').write(s)
print(f'left out: {len(names) - len(used)} of {len(names)} sea animals, {len(out)} files in all, {len(stray)} of them unknown to git')
