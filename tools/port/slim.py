#!/usr/bin/env python3
# Makes a package small: python3 -I tools/port/slim.py godot/out/build/windows/DEEPMAW.pck   (game.sh does it)
# Pictures in the form graphics cards read hardly shrink in a zip. Those of the monsters and sea animals leave the .pck; their small originals (.webp, .jpg) go in instead, with a list, and the game packs them itself at its first start
# So do the monsters: their .glb files are less than half as large as the joined models the game wants.
# (godot/game/Look/Prepared.cs). Everything else is copied as it is. Format of the .pck: Godot 4.8, version 4.
import glob, hashlib, json, os, re, struct, sys
pck = sys.argv[1]; root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot') + '/'
f = open(pck, 'rb'); head = f.read(104); assert head[:4] == b'GDPC' and struct.unpack('<I', head[4:8])[0] == 4, 'another version of the package format'
flags, base, at = struct.unpack('<IQQ', head[20:40]); assert flags == 2, 'encrypted or unknown'; f.seek(at); files = []
for _ in range(struct.unpack('<I', f.read(4))[0]):
    n = struct.unpack('<I', f.read(4))[0]; p = f.read(n).rstrip(b'\0').decode(); o, s = struct.unpack('<QQ', f.read(16)); files.append([p, base + o, s, f.read(16), struct.unpack('<I', f.read(4))[0]])
files = [e for e in files if not re.match(r'assets/sound/(pieces|music)\.(pak|json)$', e[0])]   # the option "New music" (36 MB) is not in the package: a file above 400 MiB cannot be sent. Without it the menu does not offer the choice (Ui/UiSettings.cs, HasNewMusic)
def body(e): f.seek(e[1]); return f.read(e[2])
by = {e[0]: e for e in files}; out = {}; todo = []
for e in files:
    m = re.match(r'(assets/(kaiju/hide|sea_life)/[^/]+\.(webp|jpg|png))\.import$', e[0])
    if not m or '_light.' in m[1]: continue
    to = [x for x in re.findall(r'"res://([^"]+\.ctex)"', body(e).decode()) if x in by]
    if not to: continue
    c = body(by[to[0]])[:52]; w, h = struct.unpack('<II', c[8:16]); kind, form = struct.unpack('<I', c[36:40])[0], struct.unpack('<I', c[48:52])[0]
    if kind != 0 or form not in (17, 19, 21, 22) or w % 4 or h % 4: print('stays as it is:', m[1]); continue
    src = open(root + m[1], 'rb').read(); name = 'packed/' + m[1][7:].replace('/', '_'); out[to[0]] = (name, src)
    todo.append({'from': name, 'to': to[0], 'w': w, 'h': h, 'two': bool(re.search(r'compress/normal_map=1', open(root + m[1] + '.import').read()))})
assert todo, 'no pictures found'
glb = [(os.path.basename(g)[:-4], open(g, 'rb').read()) for g in sorted(glob.glob(root + 'assets/kaiju/*_f?.glb'))]; assert len(glb) == 16
new = [(e[0], lambda e=e: body(e), e[4]) for e in files if e[0] not in out and e[0] != 'packed/list.json'] + [(n, lambda b=b: b, 0) for n, b in out.values()] + [(f'packed/{n}.glb', lambda b=b: b, 0) for n, b in glb]
h = hashlib.md5(b'2' + b''.join(b for _, b in glb) + b''.join(b for _, b in out.values()) + json.dumps(todo).encode()).hexdigest()[:10]; new.append(('packed/list.json', lambda: json.dumps({'id': h, 'forms': [n for n, _ in glb], 'files': todo}).encode(), 0))
with open(pck + '.new', 'wb') as g:
    g.write(b'\0' * 112); rows = []
    for p, get, fl in new: b = get(); o = g.tell(); g.write(b); g.write(b'\0' * (-len(b) % 16)); rows.append((p, o, len(b), hashlib.md5(b).digest(), fl))
    at = g.tell(); g.write(struct.pack('<I', len(rows)))
    for p, o, s, m, fl in rows: q = p.encode(); q += b'\0' * (-len(q) % 4); g.write(struct.pack('<I', len(q)) + q + struct.pack('<QQ', o, s) + m + struct.pack('<I', fl))
    g.seek(0); g.write(head[:20] + struct.pack('<IQQ', 2, 0, at))
f.close(); a, b = os.path.getsize(pck), os.path.getsize(pck + '.new'); os.replace(pck + '.new', pck); print(f'{len(todo)} pictures as originals: {a / 1e6:.0f} -> {b / 1e6:.0f} MB')
