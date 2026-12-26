#!/usr/bin/env python3
"""Makes the game's own list of credits, godot/assets/credits.json, from godot/LICENSES.md and docs/PORT_SOUND.md:  python3 -I tools/port/credits.py
Run it after every change of those two; game.sh does it before a build, and godot/test (Credits) fails while a source is missing. The files themselves stay the full record, this is what a player reads."""
import json, os, re
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); read = lambda p: open(os.path.join(R, p), encoding='utf-8').read()
def cells(l): return [c.strip().replace('`', '') for c in l.strip().strip('|').split('|')]
def latin(t):   # the game's font has no Japanese and no pictures; every such title has its English name beside it
    t = ''.join(c for c in t if ord(c) < 0x250 or 0x1e00 <= ord(c) < 0x2070); return re.sub(r'\s+', ' ', t).strip()
def licence(t):
    known = (('CC BY 4', 'CC BY 4.0'), ('CC-BY 4', 'CC BY 4.0'), ('CC0', 'CC0 1.0'), ('public domain: ', 'Public domain'), ('own work', ''), ('SIL Open', 'SIL Open Font License 1.1'), ('fdlibm', 'fdlibm notice'), ('MIT', 'MIT'), ('BSD', 'BSD'), ('Apache', 'Apache 2.0'), ('zlib', 'zlib')); found = [(t.index(k), v) for k, v in known if k in t]; return min(found)[1] if found else None   # what stands first is the licence, the rest is remarks
parts = {k: [] for k in ('Sea animals and plants', 'Pictures, models and surfaces', 'Sounds', 'Programs and fonts', 'Made for this game', 'Also in the game')}; seen = {}; open_ = []; sea = False
for l in read('godot/LICENSES.md').split('\n'):
    if l.startswith('<!-- sea life'): sea = True
    if l.startswith('<!-- end of sea life'): sea = False
    if not l.startswith('|') or l.startswith('|---') or l.startswith('| item '): continue
    c = cells(l); assert len(c) == 7, l; item, author, source, lic, _, _, changes = c; short = licence(lic)
    if short is None: open_.append(item); short = ''; own = True
    else: own = short == ''
    m = re.match(r'Sound (\w+): "(.*)"$', item); title = m.group(2) if m else item; url = (re.findall(r'https?://[^\s,()]+', source) or [''])[0]
    if own: sec = 'Also in the game' if item in open_ else 'Made for this game'; author = 'DEEPMAW' if item not in open_ else lic if lic.startswith('supplied by the owner') else ''; url = ''   # nothing is claimed for what nobody has confirmed
    elif sea: sec = 'Sea animals and plants'
    elif m or 'FSD50K' in item: sec = 'Sounds'
    elif any(k in item for k in ('Engine', 'runtime', 'font', 'fdlibm', 'Mesa', 'Blender', 'sharp', 'library')) and 'Human Base' not in item: sec = 'Programs and fonts'
    else: sec = 'Pictures, models and surfaces'
    title = latin(re.sub(r'\s*\((?:[^()]*\.(?:png|jpg|webp)|[^()]*/[^()]*)\)', '', title)); title = title[:1].upper() + title[1:]; author = author if own else author.split('@')[0]; key = (sec, title, author, url)
    if key in seen: continue
    seen[key] = 1; changed = not own and not re.match(r'(none|renamed only|file renamed)', changes)
    parts[sec].append({'t': title, 'a': author, 'l': short, 'u': url, **({'c': 1} if changed else {})})
have = {re.sub(r'\D', '', e['u'].split('/s/')[-1]) for e in parts['Sounds'] if '/s/' in e['u']}
for l in read('docs/PORT_SOUND.md').split('\n'):
    m = re.search(r'freesound\.org/s/(\d+)', l)
    if m and l.startswith('|') and m.group(1) not in have: c = cells(l); parts['Sounds'].append({'t': latin(c[1]), 'a': c[2].split('@')[0], 'l': licence(c[4]) or c[4], 'u': f'https://freesound.org/s/{m.group(1)}/', 'c': 1}); have.add(m.group(1))
notice = re.search(r'Copyright \(C\) 1993 by Sun.*', read('godot/core/MathF.cs')).group(0).strip()
parts['Programs and fonts'].append({'t': 'Wind spectrum of the open sea, from three.js r110 (OceanShaders.js)', 'a': 'three.js authors; Aleksandr Albert, after David Li', 'l': 'MIT', 'u': 'https://github.com/mrdoob/three.js', 'c': 1})
parts['Programs and fonts'].append({'t': 'Concentus 2.2.2, the Opus codec in C# (voices of friends)', 'a': 'Logan Stromberg; Xiph.Org Foundation, Skype Limited, CSIRO, Microsoft Corp. and the Opus authors', 'l': 'BSD 3-Clause', 'u': 'https://github.com/lostromb/concentus'})
assert 'three.js r110' in read('godot/LICENSES.md'); mit = read('godot/assets/sky/LICENSE-moon.txt').split('Permission is hereby')[1].split('Source:')[0].strip()
turtle = "The author(s) acknowledge the Digital Life project and the Department of Biodiversity, Conservation and Attractions' North West Shelf Flatback Turtle Conservation Program for creation of the 3D flatback turtle model"
out = {'parts': [{'name': k, 'rows': v} for k, v in parts.items()], 'texts': [{'name': 'fdlibm', 'text': notice}, {'name': 'Inter (font)', 'text': read('godot/ui/fonts/Inter-OFL.txt').strip()}, {'name': 'Concentus / Opus (BSD)', 'text': read('godot/game/Net/licences/Concentus-LICENSE.txt').split('This repository and its')[0].strip()}, {'name': 'Flatback turtle', 'text': turtle}, {'name': 'Moon (MIT)', 'text': read('godot/assets/sky/LICENSE-moon.txt').strip()}, {'name': 'Rings of rain (MIT)', 'text': read('godot/assets/sky/LICENSE-ripples.txt').strip()}, {'name': 'Clouds (MIT)', 'text': read('godot/assets/sky/LICENSE-clouds.txt').strip()}, {'name': 'Wind spectrum, three.js (MIT)', 'text': 'Copyright \u00a9 2010-2019 three.js authors\n\nPermission is hereby ' + mit}]}
with open(os.path.join(R, 'godot/assets/credits.json'), 'w', encoding='utf-8') as f: json.dump(out, f, ensure_ascii=False, indent=1); f.write('\n')
print(', '.join(f'{len(v)} {k}' for k, v in parts.items())); print('origin not confirmed, shown without a licence:', '; '.join(open_) or 'none')
