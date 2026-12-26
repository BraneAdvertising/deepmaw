"""Compares every free clip the game uses with the entry the data set's authors published on Zenodo (https://zenodo.org/records/4060432, FSD50K.metadata.zip) and writes the table in docs/PORT_SOUND.md.
   python3 -I tools/snd_src/proof.py <FSD50K.metadata.zip>"""
import json, os, re, sys, zipfile
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); z = zipfile.ZipFile(sys.argv[1]); D = {}
for s in ('dev', 'eval'): D.update(json.loads(z.read(f'FSD50K.metadata/{s}_clips_info_FSD50K.json')))
src = open(os.path.join(R, 'tools/port/sound/free.py')).read() + open(os.path.join(R, 'tools/port/sound/stuff.py')).read() + open(os.path.join(R, 'tools/port/sound/around.py')).read() + open(os.path.join(R, 'tools/port/sound/bake.js')).read(); use = {}
for l in open(os.path.join(R, 'snd/LICENSES.md')):
    m = re.match(r'\| tools/snd_src/free/(\w+)\.ogg \| (.*?) \| (.*?) \| https://freesound.org/s/(\d+)/', l)
    if m and (re.search(r"['\"]%s['\"]" % m[1], src) or m[1].startswith(('dog_rage', 'farm_rooster'))): use.setdefault(m[4], []).append(m[1])
rows, bad = [], []
for k in sorted(use, key=int):
    v = D.get(k); lic = (v or {}).get('license', 'NOT FOUND'); ok = lic.rstrip('/').endswith('publicdomain/zero/1.0'); bad += [] if ok else [k]
    rows.append(f"| {', '.join(use[k])} | {v['title'].strip().replace('|', '/') if v else '?'} | {v['uploader'] if v else '?'} | https://freesound.org/s/{k}/ | {'CC0 1.0' if ok else lic} |")
p = os.path.join(R, 'docs/PORT_SOUND.md'); s = open(p).read(); a, b = '<!-- clips -->\n', '<!-- /clips -->'; t = a + '| Our file(s) in tools/snd_src/free | Title | Author | Source page | Licence in the authors\' own list |\n|---|---|---|---|---|\n' + '\n'.join(rows) + '\n' + b
s = s[:s.index(a)] + t + s[s.index(b) + len(b):]; open(p, 'w').write(s); print(len(rows), 'clips,', len(bad), 'not CC0 or not found', bad)
